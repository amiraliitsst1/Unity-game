using System;
using UnityEngine;
using IranHighway.PlayerInput;
using IranHighway.World;

namespace IranHighway.Vehicle
{
    /// <summary>
    /// Arcade / sim mix driving model for the Dena Plus: engine force curve, automatic six speed
    /// gearbox, brakes, handbrake slide, tyre grip and steering that tightens with speed.
    /// </summary>
    public class PlayerVehicle : MonoBehaviour
    {
        public event Action<float> Crashed;      // severity 0..1
        public event Action<int> GearChanged;

        public float SpeedKmh { get; private set; }
        public float EngineRpm { get; private set; }
        public int Gear { get; private set; } = 1;
        public bool IsReversing => _speed < -0.4f;
        public bool ControlsEnabled { get; set; }
        public float DistanceMetres { get; private set; }
        public float TopSpeedKmh { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float LateralMs => _lateral;
        public float YawRate => _yawRate;
        public bool IsHandbraking => _input != null && _input.Handbrake;
        public bool IsBraking => _input != null && _input.Brake > 0.05f;
        public CarVisualRefs Visuals => _refs;
        public bool IsInvulnerable => _invulnerable > 0f;

        public Vector3 HalfExtents => new Vector3(0.92f, 0.8f, 2.32f);

        CarVisualRefs _refs;
        InputRouter _input;
        VehicleAudio _audio;

        float _speed;                 // forward speed, m/s (negative = reverse)
        float _lateral;               // sideways speed, m/s
        float _yaw;                   // heading in radians
        float _yawRate;
        float _steerAngle;
        float _wheelSpin;
        float _rpm;
        int _gear = 1;
        float _shiftTimer;
        float _reverseHold;
        float _invulnerable;
        float _bodyRoll, _bodyPitch;
        float _blinkTimer;
        bool _blinkOn;

        public void Initialize(InputRouter input)
        {
            _input = input;

            _refs = DenaPlusBuilder.Build(transform);
            _audio = gameObject.AddComponent<VehicleAudio>();
            _audio.Initialize();

            if (_input != null) _input.OnHornPressed += OnHornPressed;

            transform.position = new Vector3(RoadLayout.LaneCenterX(2), 0f, 0f);
            _yaw = 0f;
            ApplyTransform();
        }

        void OnDestroy()
        {
            if (_input != null) _input.OnHornPressed -= OnHornPressed;
        }

        void OnHornPressed() { }

        public void PlaceAt(float laneX, float z)
        {
            transform.position = new Vector3(laneX, 0f, z);
            _speed = 0f;
            _lateral = 0f;
            _yaw = 0f;
            _gear = 1;
            _rpm = CarSpec.IdleRpm;
            _invulnerable = 1f;
            ApplyTransform();
        }

        public void ResetDriveState(float startSpeedKmh = 0f)
        {
            _speed = startSpeedKmh / 3.6f;
            _lateral = 0f;
            _yaw = 0f;
            _yawRate = 0f;
            _steerAngle = 0f;
            _gear = 1;
            _shiftTimer = 0f;
            _reverseHold = 0f;
            _invulnerable = 1.2f;
            _rpm = CarSpec.IdleRpm;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_invulnerable > 0f) _invulnerable -= dt;

            if (_input == null) return;

            if (!ControlsEnabled)
            {
                // idle engine while paused or in the menu
                _rpm = Mathf.MoveTowards(_rpm, CarSpec.IdleRpm + (_input.Throttle > 0.1f ? 2200f : 0f), 3000f * dt);
                UpdateVisuals(dt, 0f);
                _audio.UpdateEngine(_rpm, _input.Throttle, 0f, false);
                _audio.SetHorn(_input.Horn, false);
                return;
            }

            Simulate(dt);
            UpdateVisuals(dt, dt);
            UpdateAudio();
        }

        void Simulate(float dt)
        {
            float throttle = _input.Throttle;
            float brake = _input.Brake;
            bool handbrake = _input.Handbrake;

            // ---- longitudinal -------------------------------------------------------------
            float speedNorm = Mathf.Clamp01(Mathf.Abs(_speed) / CarSpec.MaxSpeedMs);
            float engineForce = Mathf.Lerp(CarSpec.MaxDriveForce, 1.7f, speedNorm * speedNorm) * throttle;

            if (_speed < -0.2f) engineForce = 0f;   // reverse uses the brake pedal from standstill
            _speed += engineForce * dt;

            if (brake > 0.01f)
            {
                if (_speed > 0.25f)
                {
                    _speed = Mathf.Max(0f, _speed - 11.5f * brake * dt);
                    _reverseHold = 0f;
                }
                else
                {
                    _reverseHold += dt;
                    if (_reverseHold > 0.30f)
                    {
                        _speed = Mathf.Max(-8f, _speed - 4.2f * brake * dt);
                    }
                }
            }
            else
            {
                _reverseHold = 0f;
            }

            // rolling resistance and aero drag
            float drag = 0.45f + 0.0009f * _speed * _speed;
            if (throttle < 0.02f && brake < 0.02f)
            {
                float before = _speed;
                _speed = Mathf.MoveTowards(_speed, 0f, drag * dt);
                if (Mathf.Sign(before) != Mathf.Sign(_speed)) _speed = 0f;
            }
            else
            {
                _speed -= Mathf.Sign(_speed) * drag * 0.30f * dt;
            }

            if (handbrake)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, 6.5f * dt);
            }

            _speed = Mathf.Clamp(_speed, -8f, CarSpec.MaxSpeedMs);

            // ---- steering -----------------------------------------------------------------
            float targetSteer = _input.Steer;
            float maxSteer = Mathf.Lerp(0.58f, 0.085f, speedNorm);
            float targetAngle = targetSteer * maxSteer;
            float rate = Mathf.Abs(targetAngle) < Mathf.Abs(_steerAngle) ? 5.5f : 2.8f;
            _steerAngle = Mathf.MoveTowards(_steerAngle, targetAngle, rate * maxSteer * dt);

            // The grip limit caps the turn rate so the car cannot spin at highway speed.
            float steerGrip = handbrake ? 1.35f : 1f;
            float yawDemand = _speed / CarSpec.Wheelbase * Mathf.Tan(_steerAngle) * steerGrip;
            float maxYaw = Mathf.Abs(_speed) > 0.5f ? (handbrake ? 5.5f : 8.5f) / Mathf.Abs(_speed) : 3f;
            _yawRate = Mathf.Clamp(yawDemand, -maxYaw, maxYaw);

            // ---- lateral slip -------------------------------------------------------------
            float lateralGrip = handbrake ? 1.7f : 8.6f;
            _lateral -= _yawRate * _speed * dt * (handbrake ? 0.85f : 0.42f);
            _lateral *= Mathf.Exp(-lateralGrip * dt);

            _yaw += _yawRate * dt;

            // ---- move ---------------------------------------------------------------------
            Vector3 forward = new Vector3(Mathf.Sin(_yaw), 0f, Mathf.Cos(_yaw));
            Vector3 right = new Vector3(Mathf.Cos(_yaw), 0f, -Mathf.Sin(_yaw));
            Vector3 pos = transform.position + (forward * _speed + right * _lateral) * dt;

            // ---- guardrail ------------------------------------------------------------------
            float limit = RoadLayout.GuardRailOffset - 1.0f;
            if (Mathf.Abs(pos.x) > limit)
            {
                pos.x = Mathf.Sign(pos.x) * limit;
                _lateral = -_lateral * 0.25f;
                _yaw = Mathf.Lerp(_yaw, 0f, 0.25f);
                if (Mathf.Abs(_speed) > 6f)
                {
                    _speed *= 0.965f;
                    TriggerCrash(0.35f);
                }
            }

            transform.position = pos;
            Velocity = forward * _speed + right * _lateral;
            transform.rotation = Quaternion.Euler(0f, _yaw * Mathf.Rad2Deg, 0f);

            float kmh = Velocity.magnitude * 3.6f;
            SpeedKmh = kmh;
            if (kmh > TopSpeedKmh) TopSpeedKmh = kmh;
            DistanceMetres += Mathf.Abs(_speed) * dt;

            UpdateGearbox(dt, throttle);
        }

        void UpdateGearbox(float dt, float throttle)
        {
            Gear = IsReversing ? 0 : _gear;

            if (Mathf.Abs(_speed) < 2.5f && throttle > 0.05f)
            {
                // first gear launch: revs rise even before the car moves
                _rpm = Mathf.MoveTowards(_rpm, Mathf.Lerp(1500f, 3600f, throttle), 4200f * dt);
            }
            else
            {
                float ratio = CarSpec.GearRatios[Mathf.Clamp(_gear - 1, 0, CarSpec.GearRatios.Length - 1)];
                float wheelHz = Mathf.Abs(_speed) / (2f * Mathf.PI * CarSpec.WheelRadius);
                float targetRpm = wheelHz * 60f * ratio * CarSpec.FinalDrive;
                targetRpm = Mathf.Clamp(targetRpm, CarSpec.IdleRpm, CarSpec.MaxEngineRpm);
                _rpm = Mathf.Lerp(_rpm, targetRpm, dt * 8f);
            }
            _rpm = Mathf.Clamp(_rpm, CarSpec.IdleRpm, CarSpec.MaxEngineRpm);
            EngineRpm = _rpm;

            if (_shiftTimer > 0f)
            {
                _shiftTimer -= dt;
                return;
            }

            if (!IsReversing && throttle > 0.1f && _rpm > 5750f && _gear < 6)
            {
                _gear++;
                _shiftTimer = 0.35f;
                GearChanged?.Invoke(_gear);
            }
            else if (_rpm < 1650f && _gear > 1 && _speed > 1f)
            {
                _gear--;
                _shiftTimer = 0.25f;
                GearChanged?.Invoke(_gear);
            }
            Gear = IsReversing ? 0 : _gear;
        }

        void UpdateVisuals(float dt, float simulateDt)
        {
            if (_refs == null) return;

            // wheels
            _wheelSpin += (_speed / CarSpec.WheelRadius) * Mathf.Rad2Deg * dt;
            if (_wheelSpin > 360f) _wheelSpin -= 360f;
            if (_wheelSpin < -360f) _wheelSpin += 360f;
            if (_refs.SpinPivots != null)
            {
                for (int i = 0; i < _refs.SpinPivots.Length; i++)
                    _refs.SpinPivots[i].localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);
            }
            if (_refs.SteerPivots != null)
            {
                for (int i = 0; i < _refs.SteerPivots.Length; i++)
                    _refs.SteerPivots[i].localRotation = Quaternion.Euler(0f, _steerAngle * Mathf.Rad2Deg, 0f);
            }

            // steering wheel and needle
            if (_refs.SteeringWheel != null)
                _refs.SteeringWheel.localRotation = Quaternion.Euler(-22f, 0f, -_steerAngle * Mathf.Rad2Deg * 2.4f);
            if (_refs.SpeedNeedle != null)
            {
                float angle = Mathf.Lerp(210f, -30f, Mathf.Clamp01(SpeedKmh / 220f));
                _refs.SpeedNeedle.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // body roll and pitch on the shell only, wheels stay on the road
            float rollTarget = Mathf.Clamp(-_lateral * 1.2f - _yawRate * _speed * 0.01f, -4f, 4f);
            float pitchTarget = Mathf.Clamp(-(_speed - _lastSpeed) / Mathf.Max(0.001f, dt) * 0.12f, -3.5f, 3.5f);
            _lastSpeed = _speed;
            _bodyRoll = Mathf.Lerp(_bodyRoll, rollTarget, dt * 6f);
            _bodyPitch = Mathf.Lerp(_bodyPitch, pitchTarget, dt * 4f);
            if (_refs.BodyVisual != null)
                _refs.BodyVisual.localRotation = Quaternion.Euler(_bodyPitch, 0f, _bodyRoll);

            // brake lights
            if (_refs.TailLightMaterial != null)
            {
                Color c = IsBraking || IsHandbraking ? new Color(0.9f, 0.06f, 0.03f) * 1.6f : new Color(0.45f, 0.03f, 0.02f);
                _refs.TailLightMaterial.SetColor("_EmissionColor", c);
            }

            // turn signals, 1.4 Hz
            if (_refs.LeftIndicator != null && _refs.RightIndicator != null)
            {
                bool left = _input != null && _input.LeftIndicator;
                bool right = _input != null && _input.RightIndicator;
                _blinkTimer += dt;
                if (_blinkTimer > 0.36f) { _blinkTimer = 0f; _blinkOn = !_blinkOn; }
                Color on = new Color(1f, 0.55f, 0.05f) * 2.2f;
                Color off = Color.black;
                _refs.LeftIndicator.material.SetColor("_EmissionColor", left && _blinkOn ? on : off);
                _refs.RightIndicator.material.SetColor("_EmissionColor", right && _blinkOn ? on : off);
            }
        }

        float _lastSpeed;

        void UpdateAudio()
        {
            if (_audio == null) return;
            _audio.UpdateEngine(EngineRpm, _input.Throttle, SpeedKmh, ControlsEnabled);
            _audio.SetHorn(_input.Horn, ControlsEnabled);
        }

        void ApplyTransform()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw * Mathf.Rad2Deg, 0f);
        }

        /// <summary>Called when traffic or the guardrail hits the car.</summary>
        public void ApplyCollision(Vector3 otherPosition, float otherSpeedMs, float severity)
        {
            if (_invulnerable > 0f) return;

            float hitFromSide = Mathf.Sign(otherPosition.x - transform.position.x);
            _speed *= Mathf.Lerp(0.72f, 0.35f, severity);
            _lateral += hitFromSide * Mathf.Lerp(1.5f, 4.5f, severity);
            _yaw += hitFromSide * 0.02f * severity;
            _invulnerable = 1.1f;
            TriggerCrash(severity);
        }

        void TriggerCrash(float severity)
        {
            if (_audio != null) _audio.PlayCrash(severity);
            Crashed?.Invoke(Mathf.Clamp01(severity));
        }

        /// <summary>Scrapes the guardrail without a full hit.</summary>
        public void Scrape() { }
    }
}
