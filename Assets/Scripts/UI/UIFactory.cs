using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IranHighway.World;

namespace IranHighway.UI
{
    /// <summary>Pointer press / release helper used by the driving buttons.</summary>
    public class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action OnDown;
        public Action OnUp;
        public bool IsDown { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsDown = true;
            OnDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) { Release(); }
        public void OnPointerExit(PointerEventData eventData) { Release(); }
        void OnDisable() { Release(); }

        void Release()
        {
            if (!IsDown) return;
            IsDown = false;
            OnUp?.Invoke();
        }
    }

    /// <summary>Small helpers that create uGUI objects from code, so no prefabs are needed.</summary>
    public static class UIFactory
    {
        static Font _font;
        static Sprite _round;
        static Sprite _circle;

        public static readonly Color PanelColor = new Color(0.04f, 0.05f, 0.07f, 0.78f);
        public static readonly Color AccentColor = new Color(0.95f, 0.72f, 0.16f, 1f);
        public static readonly Color ButtonColor = new Color(0.13f, 0.15f, 0.19f, 0.92f);
        public static readonly Color ActiveColor = new Color(0.86f, 0.30f, 0.08f, 0.96f);
        public static readonly Color GasColor = new Color(0.10f, 0.48f, 0.26f, 0.9f);
        public static readonly Color BrakeColor = new Color(0.55f, 0.12f, 0.10f, 0.9f);

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        public static Sprite RoundSprite
        {
            get
            {
                if (_round == null)
                {
                    var tex = TextureFactory.RoundedRect;
                    _round = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                        SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
                }
                return _round;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circle == null)
                {
                    var tex = TextureFactory.SoftCircle;
                    _circle = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
                return _circle;
            }
        }

        public static Canvas CreateCanvas(Transform parent, string name, int sortOrder = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Node(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Node(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Color color, bool rounded = true)
        {
            var rt = Node(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = rounded ? RoundSprite : null;
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, bool bold = true)
        {
            var rt = Node(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = fontSize;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, int fontSize, Color bg, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Action onClick, out Text labelText)
        {
            var rt = Node(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.68f, 0.68f, 0.68f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.05f;
            cb.colorMultiplier = 1.2f;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            labelText = Label(rt, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        public static PressButton HoldButton(Transform parent, string name, string label, int fontSize, Color bg, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, out Text labelText)
        {
            var rt = Node(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = CircleSprite;
            img.type = Image.Type.Simple;
            img.color = bg;
            img.raycastTarget = true;
            var press = rt.gameObject.AddComponent<PressButton>();

            labelText = Label(rt, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            return press;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
