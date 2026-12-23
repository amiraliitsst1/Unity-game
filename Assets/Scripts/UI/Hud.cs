using UnityEngine;
using UnityEngine.UI;
using IranHighway.Gameplay;
using IranHighway.Vehicle;
using IranHighway.Cameras;

namespace IranHighway.UI
{
    /// <summary>Speed, rpm, gear, laei score, successful passes and the best record.</summary>
    public class Hud : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        public MobileControls Controls { get; private set; }

        Text _scoreValue, _chainText, _bestText, _popupText, _speedValue, _gearValue, _cameraText, _recordText;
        Image _rpmFill, _rpmBack;
        CanvasGroup _popupGroup;
        RectTransform _popupRt;
        float _popupTimer;
        float _currentScoreShown;
        float _hitFlash;
        Image _flashImage;

        public void Build(Transform canvasRoot, System.Action onPause)
        {
            Root = UIFactory.Stretch("Hud", canvasRoot);

            // score block, top left
            UIFactory.Panel(Root, "ScorePanel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(26f, -22f), new Vector2(430f, 158f), UIFactory.PanelColor);
            UIFactory.Label(Root, "ScoreTitle", "SCORE", 24, new Color(0.75f, 0.78f, 0.82f), TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46f, -34f), new Vector2(300f, 28f));
            _scoreValue = UIFactory.Label(Root, "ScoreValue", "0", 54, Color.white, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(44f, -56f), new Vector2(400f, 62f));
            _chainText = UIFactory.Label(Root, "ChainText", "CHAIN x1.0", 22, UIFactory.AccentColor, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46f, -124f), new Vector2(400f, 26f));
            _bestText = UIFactory.Label(Root, "BestText", "BEST 0", 20, new Color(0.82f, 0.85f, 0.88f), TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46f, -150f), new Vector2(400f, 24f));

            // near miss popup, top centre
            _popupRt = UIFactory.Node("Popup", Root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0f, -150f), new Vector2(900f, 80f));
            _popupGroup = _popupRt.gameObject.AddComponent<CanvasGroup>();
            _popupGroup.alpha = 0f;
            _popupText = UIFactory.Label(_popupRt, "PopupText", "", 46, UIFactory.AccentColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _popupText.rectTransform.offsetMin = Vector2.zero;
            _popupText.rectTransform.offsetMax = Vector2.zero;

            _recordText = UIFactory.Label(Root, "RecordText", "NEW RECORD!", 34, new Color(0.4f, 1f, 0.6f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -230f), new Vector2(600f, 40f));
            _recordText.gameObject.SetActive(false);

            // instrument cluster, bottom centre
            UIFactory.Panel(Root, "Cluster", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0f, 34f), new Vector2(560f, 132f), new Color(0.03f, 0.04f, 0.06f, 0.82f));
            _speedValue = UIFactory.Label(Root, "SpeedValue", "0", 64, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-282f, 66f), new Vector2(190f, 90f));
            UIFactory.Label(Root, "SpeedUnit", "km/h", 22, new Color(0.72f, 0.76f, 0.8f), TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-100f, 66f), new Vector2(90f, 60f));

            _rpmBack = UIFactory.Panel(Root, "RpmBack", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(6f, 52f), new Vector2(250f, 18f), new Color(0.18f, 0.19f, 0.22f, 1f));
            _rpmFill = UIFactory.Panel(Root, "RpmFill", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0f, 0.5f),
                new Vector2(0f, 52f), new Vector2(250f, 18f), UIFactory.AccentColor);
            var rpmRt = _rpmFill.rectTransform;
            rpmRt.anchorMin = new Vector2(0.5f, 0f);
            rpmRt.anchorMax = new Vector2(0.5f, 0f);
            rpmRt.pivot = new Vector2(0f, 0f);
            rpmRt.anchoredPosition = new Vector2(-125f + 6f, 52f);
            _rpmFill.type = Image.Type.Filled;
            _rpmFill.fillMethod = Image.FillMethod.Horizontal;
            _rpmFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _rpmFill.fillAmount = 0f;
            UIFactory.Label(Root, "RpmLabel", "RPM", 18, new Color(0.6f, 0.63f, 0.68f), TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(6f, 22f), new Vector2(120f, 24f));
            _gearValue = UIFactory.Label(Root, "GearValue", "D1", 56, UIFactory.AccentColor, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200f, 62f), new Vector2(120f, 80f));

            // camera name and buttons
            _cameraText = UIFactory.Label(Root, "CameraText", "CHASE", 20, new Color(0.8f, 0.83f, 0.88f), TextAnchor.MiddleRight,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f, -92f), new Vector2(220f, 26f));
            UIFactory.Btn(Root, "PauseBtn", "II", 30, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f, -18f), new Vector2(78f, 62f), onPause, out _);

            // crash flash
            var flash = UIFactory.Panel(Root, "Flash", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.8f, 0.05f, 0.02f, 0f), false);
            var frt = flash.rectTransform;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            _flashImage = flash;

            Controls = gameObject.AddComponent<MobileControls>();
            Controls.Build(Root);
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        public void ShowNearMiss(int points, int chain, float quality)
        {
            _popupText.text = (quality > 0.75f ? "INSANE PASS +" : "NEAR MISS +") + points + "   x" + (1f + chain * 0.18f).ToString("0.0");
            _popupText.color = Color.Lerp(UIFactory.AccentColor, new Color(1f, 0.42f, 0.15f), quality);
            _popupTimer = 1.1f;
        }

        public void ShowChainBroken(int lostChain)
        {
            if (lostChain < 3) return;
            _popupText.text = "CRASH - CHAIN x" + (1f + lostChain * 0.18f).ToString("0.0") + " LOST";
            _popupText.color = new Color(1f, 0.35f, 0.30f);
            _popupTimer = 1.4f;
        }

        public void ShowNewRecord()
        {
            if (_recordText != null) _recordText.gameObject.SetActive(true);
        }

        public void FlashCrash(float severity)
        {
            _hitFlash = Mathf.Clamp01(0.25f + severity);
        }

        public void Tick(PlayerVehicle car, NearMissSystem scoring, DriveCamera camera, float dt)
        {
            if (car == null || scoring == null) return;

            _currentScoreShown = Mathf.Lerp(_currentScoreShown, scoring.Score, dt * 9f);
            _scoreValue.text = Mathf.RoundToInt(_currentScoreShown).ToString("N0");
            _chainText.text = "CHAIN x" + (1f + scoring.Chain * 0.18f).ToString("0.0") + "   PASSES " + scoring.NearMissCount;
            _bestText.text = "BEST " + Mathf.Max(scoring.BestScore, scoring.Score).ToString("N0");
            _speedValue.text = Mathf.RoundToInt(car.SpeedKmh).ToString("0");
            _gearValue.text = car.IsReversing ? "R" : "D" + Mathf.Clamp(car.Gear, 1, 6);
            _rpmFill.fillAmount = Mathf.Clamp01(car.EngineRpm / Vehicle.CarSpec.MaxEngineRpm);
            if (_rpmFill.fillAmount > 0.86f) _rpmFill.color = new Color(0.92f, 0.24f, 0.12f);
            else _rpmFill.color = UIFactory.AccentColor;
            if (camera != null) _cameraText.text = camera.ModeName;

            // popup animation
            if (_popupTimer > 0f)
            {
                _popupTimer -= dt;
                _popupGroup.alpha = Mathf.Clamp01(_popupTimer / 0.35f);
                _popupRt.anchoredPosition = new Vector2(0f, -150f + (1.1f - Mathf.Min(1.1f, _popupTimer)) * 26f);
            }
            else
            {
                _popupGroup.alpha = Mathf.MoveTowards(_popupGroup.alpha, 0f, dt * 4f);
            }

            if (_hitFlash > 0f)
            {
                _hitFlash = Mathf.MoveTowards(_hitFlash, 0f, dt * 3.2f);
                _flashImage.color = new Color(0.8f, 0.05f, 0.02f, _hitFlash * 0.5f);
            }
            else
            {
                _flashImage.color = new Color(0.8f, 0.05f, 0.02f, 0f);
            }

            Controls.Tick();
        }
    }
}
