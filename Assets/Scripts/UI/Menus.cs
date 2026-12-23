using System;
using UnityEngine;
using UnityEngine.UI;
using IranHighway.Core;

namespace IranHighway.UI
{
    /// <summary>Start screen: traffic amount, traffic speed, two-way traffic and graphics quality.</summary>
    public class MainMenu : MonoBehaviour
    {
        RectTransform _root;
        GameSettings _settings;
        Action<GameSettings> _onStart;

        Text _trafficValue, _speedValue, _twoWayValue, _bestValue, _topSpeedValue;
        Image[] _qualityBgs = new Image[3];
        Text[] _qualityLabels = new Text[3];

        public void Build(Transform canvasRoot, GameSettings settings, Action<GameSettings> onStart)
        {
            _settings = settings;
            _onStart = onStart;

            _root = UIFactory.Stretch("MainMenu", canvasRoot);
            var dim = UIFactory.Panel(_root, "Dim", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.03f, 0.05f, 0.55f), false);
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;

            var card = UIFactory.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 830f), new Color(0.05f, 0.06f, 0.09f, 0.94f));

            UIFactory.Label(card.transform, "Title", "IRAN HIGHWAY", 76, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -84f), new Vector2(900f, 90f));
            UIFactory.Label(card.transform, "Subtitle", "DENA PLUS  •  LAEI RUN  •  PHASE 1", 26, UIFactory.AccentColor,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0f, -146f), new Vector2(900f, 40f));

            // row 1: traffic amount
            RowLabel(card.transform, "TRAFFIC CARS", -236f);
            _trafficValue = RowValue(card.transform, -236f);
            SmallBtn(card.transform, "-", new Vector2(-410f, 236f), () => { _settings.TrafficCount -= 2; _settings.Clamp(); Refresh(); });
            SmallBtn(card.transform, "+", new Vector2(-318f, 236f), () => { _settings.TrafficCount += 2; _settings.Clamp(); Refresh(); });

            // row 2: traffic speed
            RowLabel(card.transform, "TRAFFIC SPEED", -316f);
            _speedValue = RowValue(card.transform, -316f);
            SmallBtn(card.transform, "-", new Vector2(-410f, 316f), () => { _settings.TrafficSpeedScale -= 0.1f; _settings.Clamp(); Refresh(); });
            SmallBtn(card.transform, "+", new Vector2(-318f, 316f), () => { _settings.TrafficSpeedScale += 0.1f; _settings.Clamp(); Refresh(); });

            // row 3: two-way traffic
            RowLabel(card.transform, "TWO-WAY TRAFFIC", -396f);
            var twoWay = UIFactory.Btn(card.transform, "TwoWay", "OFF", 28, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60f, -396f), new Vector2(240f, 60f),
                () => { _settings.TwoWayTraffic = !_settings.TwoWayTraffic; Refresh(); }, out _twoWayValue);
            if (twoWay == null) return;

            // row 4: graphics quality
            RowLabel(card.transform, "GRAPHICS QUALITY", -476f);
            string[] names = { "LOW", "MEDIUM", "HIGH" };
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                _qualityBgs[i] = UIFactory.Btn(card.transform, "Quality" + i, names[i], 22, UIFactory.ButtonColor, Color.white,
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                    new Vector2(-60f - (2 - i) * 150f, -476f), new Vector2(140f, 60f),
                    () => { _settings.Quality = (QualityPreset)captured; Refresh(); }, out _qualityLabels[i]).targetGraphic as Image;
            }

            // records
            _bestValue = UIFactory.Label(card.transform, "BestValue", "BEST RECORD 0", 30, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60f, -574f), new Vector2(600f, 40f));
            _topSpeedValue = UIFactory.Label(card.transform, "TopSpeed", "TOP SPEED 0 km/h", 24, new Color(0.75f, 0.78f, 0.84f),
                TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(60f, -612f), new Vector2(600f, 40f));

            UIFactory.Btn(card.transform, "Start", "START DRIVING", 42, new Color(0.86f, 0.42f, 0.10f, 0.98f), Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0f, 44f), new Vector2(520f, 104f),
                () => { _settings.Save(); _onStart?.Invoke(_settings); }, out _);

            UIFactory.Label(card.transform, "Hint", "Keyboard: WASD / arrows to drive, SPACE handbrake, C camera, Q / E signals, ESC pause",
                18, new Color(0.62f, 0.66f, 0.72f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), new Vector2(0f, 12f), new Vector2(940f, 26f));
        }

        void RowLabel(Transform parent, string text, float y)
        {
            UIFactory.Label(parent, "Label_" + text, text, 30, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60f, y), new Vector2(420f, 56f));
        }

        Text RowValue(Transform parent, float y)
        {
            return UIFactory.Label(parent, "Value" + y, "0", 32, UIFactory.AccentColor, TextAnchor.MiddleRight,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-530f, y), new Vector2(190f, 56f));
        }

        void SmallBtn(Transform parent, string label, Vector2 anchoredPos, Action action)
        {
            // anchoredPos.y is the positive row offset, convert to top-anchored negative y
            UIFactory.Btn(parent, "Btn" + label + anchoredPos.y, label, 34, UIFactory.ButtonColor, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(anchoredPos.x, -anchoredPos.y), new Vector2(84f, 60f), action, out _);
        }

        public void Refresh()
        {
            _settings.Clamp();
            if (_trafficValue != null) _trafficValue.text = _settings.TrafficCount.ToString();
            if (_speedValue != null) _speedValue.text = Mathf.RoundToInt(_settings.TrafficSpeedScale * 100f) + "%";
            if (_twoWayValue != null) _twoWayValue.text = _settings.TwoWayTraffic ? "ON" : "OFF";
            for (int i = 0; i < 3; i++)
            {
                if (_qualityBgs[i] == null || _qualityLabels[i] == null) continue;
                bool active = (int)_settings.Quality == i;
                _qualityBgs[i].color = active ? UIFactory.ActiveColor : UIFactory.ButtonColor;
                _qualityLabels[i].color = Color.white;
            }
            if (_bestValue != null) _bestValue.text = "BEST RECORD " + SaveData.BestScore.ToString("N0");
            if (_topSpeedValue != null) _topSpeedValue.text = "TOP SPEED " + Mathf.RoundToInt(SaveData.BestSpeedKmh) + " km/h";
        }

        public void Show()
        {
            if (_root != null) _root.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (_root != null) _root.gameObject.SetActive(false);
        }
    }

    /// <summary>Pause overlay with the run summary and three choices.</summary>
    public class PauseMenu : MonoBehaviour
    {
        RectTransform _root;
        Text _scoreText, _chainText, _bestText;

        public void Build(Transform canvasRoot, Action onResume, Action onRestart, Action onMenu)
        {
            _root = UIFactory.Stretch("PauseMenu", canvasRoot);
            var dim = UIFactory.Panel(_root, "Dim", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.03f, 0.05f, 0.72f), false);
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;

            var card = UIFactory.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 640f), new Color(0.05f, 0.06f, 0.09f, 0.96f));

            UIFactory.Label(card.transform, "Title", "PAUSED", 62, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -76f), new Vector2(700f, 80f));

            _scoreText = UIFactory.Label(card.transform, "Score", "SCORE 0", 34, UIFactory.AccentColor, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -170f), new Vector2(700f, 44f));
            _chainText = UIFactory.Label(card.transform, "Chain", "PASSES 0", 28, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -218f), new Vector2(700f, 40f));
            _bestText = UIFactory.Label(card.transform, "Best", "BEST 0", 26, new Color(0.75f, 0.79f, 0.85f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -262f), new Vector2(700f, 40f));

            UIFactory.Btn(card.transform, "Resume", "RESUME", 34, new Color(0.12f, 0.48f, 0.26f, 0.96f), Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0f, 226f), new Vector2(480f, 84f),
                onResume, out _);
            UIFactory.Btn(card.transform, "Restart", "RESTART RUN", 30, UIFactory.ButtonColor, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0f, 130f), new Vector2(480f, 74f),
                onRestart, out _);
            UIFactory.Btn(card.transform, "Menu", "MAIN MENU", 30, UIFactory.ButtonColor, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0f, 44f), new Vector2(480f, 74f),
                onMenu, out _);

            Hide();
        }

        public void Show(int score, int passes, int best)
        {
            if (_scoreText != null) _scoreText.text = "SCORE " + score.ToString("N0");
            if (_chainText != null) _chainText.text = "PASSES " + passes;
            if (_bestText != null) _bestText.text = "BEST " + best.ToString("N0");
            if (_root != null) _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null) _root.gameObject.SetActive(false);
        }
    }
}
