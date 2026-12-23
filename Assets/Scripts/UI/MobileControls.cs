using UnityEngine;
using UnityEngine.UI;
using IranHighway.PlayerInput;

namespace IranHighway.UI
{
    /// <summary>
    /// On screen buttons: left / right, gas, brake, handbrake, horn, turn signals and camera.
    /// Every button writes to the same InputRouter state the keyboard uses.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        InputRouter _input;
        Text _indicatorLeftLabel, _indicatorRightLabel;
        Image _indicatorLeftBg, _indicatorRightBg;
        bool _leftDown, _rightDown, _gasDown, _brakeDown, _handDown;

        public void Build(Transform parent)
        {
            _input = InputRouter.Instance;

            // Steering pads, bottom left
            var left = UIFactory.HoldButton(parent, "BtnLeft", "<", 64, UIFactory.ButtonColor, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(36f, 34f), new Vector2(160f, 160f), out _);
            left.OnDown = () => { _leftDown = true; ApplySteer(); };
            left.OnUp = () => { _leftDown = false; ApplySteer(); };

            var right = UIFactory.HoldButton(parent, "BtnRight", ">", 64, UIFactory.ButtonColor, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(212f, 34f), new Vector2(160f, 160f), out _);
            right.OnDown = () => { _rightDown = true; ApplySteer(); };
            right.OnUp = () => { _rightDown = false; ApplySteer(); };

            // Pedals, bottom right
            var gas = UIFactory.HoldButton(parent, "BtnGas", "GAS", 30, UIFactory.GasColor, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-38f, 34f), new Vector2(178f, 178f), out _);
            gas.OnDown = () => { _gasDown = true; WritePedals(); };
            gas.OnUp = () => { _gasDown = false; WritePedals(); };

            var brake = UIFactory.HoldButton(parent, "BtnBrake", "BRAKE", 26, UIFactory.BrakeColor, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-238f, 34f), new Vector2(160f, 160f), out _);
            brake.OnDown = () => { _brakeDown = true; WritePedals(); };
            brake.OnUp = () => { _brakeDown = false; WritePedals(); };

            var hand = UIFactory.HoldButton(parent, "BtnHand", "HAND\nBRAKE", 22, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-238f, 208f), new Vector2(160f, 96f), out _);
            hand.OnDown = () => { _handDown = true; _input.SetTouchHandbrake(true); };
            hand.OnUp = () => { _handDown = false; _input.SetTouchHandbrake(false); };

            var horn = UIFactory.HoldButton(parent, "BtnHorn", "HORN", 26, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-38f, 226f), new Vector2(178f, 76f), out _);
            horn.OnDown = () => _input.SetTouchHorn(true);
            horn.OnUp = () => _input.SetTouchHorn(false);

            // Turn signals and camera, top right
            var cam = UIFactory.Btn(parent, "BtnCam", "CAM", 22, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-118f, -18f), new Vector2(86f, 62f), null, out _);
            if (cam != null) cam.onClick.AddListener(() => _input.TriggerCameraSwitch());

            _indicatorLeftBg = UIFactory.Btn(parent, "BtnIndLeft", "L", 30, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f, -150f), new Vector2(86f, 62f),
                () => _input.ToggleIndicator(true), out _indicatorLeftLabel).targetGraphic as Image;

            _indicatorRightBg = UIFactory.Btn(parent, "BtnIndRight", "R", 30, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-118f, -150f), new Vector2(86f, 62f),
                () => _input.ToggleIndicator(false), out _indicatorRightLabel).targetGraphic as Image;
        }

        void ApplySteer()
        {
            if (_input == null) return;
            float steer = 0f;
            if (_leftDown) steer -= 1f;
            if (_rightDown) steer += 1f;
            _input.SetTouchSteer(steer);
        }

        void WritePedals()
        {
            if (_input == null) return;
            _input.SetTouchThrottle(_gasDown ? 1f : 0f);
            _input.SetTouchBrake(_brakeDown ? 1f : 0f);
        }

        public void Tick()
        {
            if (_input == null) return;
            if (_indicatorLeftBg != null)
                _indicatorLeftBg.color = _input.LeftIndicator ? UIFactory.ActiveColor : UIFactory.ButtonColor;
            if (_indicatorRightBg != null)
                _indicatorRightBg.color = _input.RightIndicator ? UIFactory.ActiveColor : UIFactory.ButtonColor;
        }

        public void ReleaseAll()
        {
            _leftDown = _rightDown = _gasDown = _brakeDown = _handDown = false;
            if (_input != null) _input.ResetDriveInput();
        }

        void OnDisable()
        {
            ReleaseAll();
        }
    }
}
