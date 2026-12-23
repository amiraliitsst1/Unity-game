using System;
using UnityEngine;

namespace IranHighway.PlayerInput
{
    /// <summary>
    /// One input state for keyboard and on-screen buttons. UI buttons write the same fields as
    /// the keyboard, so touch and desktop behave identically.
    /// </summary>
    public class InputRouter : MonoBehaviour
    {
        public static InputRouter Instance { get; private set; }

        public float Steer { get; private set; }       // -1 left .. +1 right
        public float Throttle { get; private set; }    // 0 .. 1
        public float Brake { get; private set; }       // 0 .. 1
        public bool Handbrake { get; private set; }
        public bool Horn { get; private set; }
        public bool LeftIndicator { get; private set; }
        public bool RightIndicator { get; private set; }

        // Values written by the touch UI.
        float _touchSteer, _touchThrottle, _touchBrake;
        bool _touchHandbrake, _touchHorn, _blinkLeft, _blinkRight;

        public event Action OnCameraSwitch;
        public event Action OnHornPressed;
        public event Action OnPausePressed;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetTouchSteer(float v) { _touchSteer = Mathf.Clamp(v, -1f, 1f); }
        public void SetTouchThrottle(float v) { _touchThrottle = Mathf.Clamp01(v); }
        public void SetTouchBrake(float v) { _touchBrake = Mathf.Clamp01(v); }
        public void SetTouchHandbrake(bool v) { _touchHandbrake = v; }
        public void SetTouchHorn(bool v)
        {
            if (v && !_touchHorn) OnHornPressed?.Invoke();
            _touchHorn = v;
        }

        public void ToggleIndicator(bool left)
        {
            if (left)
            {
                _blinkLeft = !_blinkLeft;
                if (_blinkLeft) _blinkRight = false;
            }
            else
            {
                _blinkRight = !_blinkRight;
                if (_blinkRight) _blinkLeft = false;
            }
        }

        public void TriggerCameraSwitch() { OnCameraSwitch?.Invoke(); }
        public void TriggerPause() { OnPausePressed?.Invoke(); }

        public void ResetDriveInput()
        {
            _touchSteer = _touchThrottle = _touchBrake = 0f;
            _touchHandbrake = _touchHorn = false;
        }

        void Update()
        {
            float keySteer = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keySteer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keySteer += 1f;

            float keyThrottle = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f;
            float keyBrake = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ? 1f : 0f;

            Steer = Mathf.Abs(_touchSteer) > 0.01f ? _touchSteer : keySteer;
            Throttle = Mathf.Max(_touchThrottle, keyThrottle);
            Brake = Mathf.Max(_touchBrake, keyBrake);
            Handbrake = _touchHandbrake || Input.GetKey(KeyCode.Space);
            Horn = _touchHorn || Input.GetKey(KeyCode.H);
            LeftIndicator = _blinkLeft;
            RightIndicator = _blinkRight;

            if (Input.GetKeyDown(KeyCode.C)) OnCameraSwitch?.Invoke();
            if (Input.GetKeyDown(KeyCode.Q)) ToggleIndicator(true);
            if (Input.GetKeyDown(KeyCode.E)) ToggleIndicator(false);
            if (Input.GetKeyDown(KeyCode.H)) OnHornPressed?.Invoke();
            if (Input.GetKeyDown(KeyCode.Escape)) OnPausePressed?.Invoke();
        }
    }
}
