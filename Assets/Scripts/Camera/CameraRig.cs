using UnityEngine;
using IranHighway.Vehicle;

namespace IranHighway.Cameras
{
    public enum CameraMode { Cockpit = 0, Chase = 1, FarChase = 2, Hood = 3 }

    /// <summary>
    /// Four camera views: inside the cabin, two chase views and a bonnet view. Crash shake is
    /// applied on top of the base transform.
    /// </summary>
    public class DriveCamera : MonoBehaviour
    {
        public CameraMode Mode { get; private set; } = CameraMode.Chase;
        public string ModeName
        {
            get
            {
                switch (Mode)
                {
                    case CameraMode.Cockpit: return "COCKPIT";
                    case CameraMode.Hood: return "BONNET";
                    case CameraMode.FarChase: return "FAR";
                    default: return "CHASE";
                }
            }
        }

        PlayerVehicle _car;
        Camera _camera;
        Vector3 _chasePos;
        Vector3 _chaseVel;
        float _shake;
        float _speedBlend;
        bool _shakeEnabled = true;

        public Camera Cam => _camera;

        public void Initialize(PlayerVehicle car, bool cameraShake)
        {
            _car = car;
            _shakeEnabled = cameraShake;
            _camera = GetComponent<Camera>();
            if (_camera == null) _camera = gameObject.AddComponent<Camera>();
            _camera.fieldOfView = 62f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 1600f;
            _camera.allowHDR = true;
            _camera.allowMSAA = true;
            if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            if (car != null && car.Visuals != null && car.Visuals.ChaseAnchor != null)
                _chasePos = car.Visuals.ChaseAnchor.position + new Vector3(0f, 2.1f, -6.5f);
            ApplyMode();
        }

        public void NextMode()
        {
            Mode = (CameraMode)(((int)Mode + 1) % 4);
            ApplyMode();
        }

        public void SetMode(CameraMode mode)
        {
            Mode = mode;
            ApplyMode();
        }

        void ApplyMode()
        {
            if (_camera == null) return;
            switch (Mode)
            {
                case CameraMode.Cockpit: _camera.fieldOfView = 68f; break;
                case CameraMode.Hood: _camera.fieldOfView = 65f; break;
                case CameraMode.FarChase: _camera.fieldOfView = 58f; break;
                default: _camera.fieldOfView = 62f; break;
            }
        }

        public void Shake(float amount)
        {
            if (!_shakeEnabled) return;
            _shake = Mathf.Max(_shake, amount);
        }

        void LateUpdate()
        {
            if (_car == null || _camera == null) return;
            var refs = _car.Visuals;
            if (refs == null) return;

            float speedNorm = Mathf.Clamp01(_car.SpeedKmh / 190f);
            _speedBlend = Mathf.Lerp(_speedBlend, speedNorm, Time.deltaTime * 2f);

            if (Mode == CameraMode.Cockpit && refs.CockpitAnchor != null)
            {
                transform.position = refs.CockpitAnchor.position;
                transform.rotation = Quaternion.Slerp(transform.rotation, refs.CockpitAnchor.rotation, Time.deltaTime * 12f);
                _camera.fieldOfView = Mathf.Lerp(66f, 74f, _speedBlend);
            }
            else if (Mode == CameraMode.Hood && refs.BodyVisual != null)
            {
                Vector3 pos = refs.BodyVisual.TransformPoint(new Vector3(0f, 1.18f, 0.95f));
                transform.position = pos;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(6f, _car.transform.eulerAngles.y, 0f), Time.deltaTime * 10f);
                _camera.fieldOfView = Mathf.Lerp(62f, 70f, _speedBlend);
            }
            else
            {
                bool far = Mode == CameraMode.FarChase;
                float distance = far ? 11.5f : 6.6f;
                float height = far ? 3.7f : 2.25f;
                Vector3 target = _car.transform.position + _car.transform.forward * (far ? 4f : 2.5f) + Vector3.up * (far ? 1.0f : 0.9f);
                Vector3 desired = _car.transform.position - _car.transform.forward * distance + Vector3.up * height;

                _chasePos = Vector3.SmoothDamp(_chasePos, desired, ref _chaseVel, far ? 0.28f : 0.16f);
                transform.position = _chasePos;

                Vector3 look = target - _chasePos;
                if (look.sqrMagnitude > 0.01f)
                {
                    Quaternion rot = Quaternion.LookRotation(look.normalized, Vector3.up);
                    rot *= Quaternion.Euler(-2f, 0f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 8f);
                }
                _camera.fieldOfView = Mathf.Lerp(far ? 54f : 60f, far ? 58f : 70f, _speedBlend);
            }

            if (_shake > 0.001f)
            {
                float s = _shake;
                transform.position += new Vector3(Random.Range(-s, s), Random.Range(-s, s) * 0.7f, Random.Range(-s, s)) * 0.35f;
                transform.rotation *= Quaternion.Euler(Random.Range(-s, s) * 1.5f, Random.Range(-s, s) * 1.5f, Random.Range(-s, s) * 1.2f);
                _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.4f);
            }
        }
    }
}
