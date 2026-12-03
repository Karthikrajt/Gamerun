using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WildRun
{
    /// <summary>Builds uGUI elements from code with a consistent look (rounded panels, outlined text).</summary>
    public static class UIFactory
    {
        public static readonly Color Gold = new Color(1f, 0.78f, 0.22f);
        public static readonly Color Leaf = new Color(0.30f, 0.68f, 0.24f);
        public static readonly Color Ember = new Color(0.93f, 0.45f, 0.12f);
        public static readonly Color Panel = new Color(0.06f, 0.10f, 0.06f, 0.78f);
        public static readonly Color Cream = new Color(1f, 0.96f, 0.86f);

        private static Font _font;
        private static Sprite _rounded;
        private static Sprite _circle;

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
#if UNITY_2022_2_OR_NEWER
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                return _font;
            }
        }

        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = CreateRoundedSprite(64, 22));
        public static Sprite Circle => _circle != null ? _circle : (_circle = CreateRoundedSprite(64, 32));

        public static Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject("UI");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && WILDRUN_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return rt;
        }

        public static Image CreateImage(RectTransform rt, Color color, Sprite sprite = null, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = raycast;
            return image;
        }

        public static Text CreateText(string name, Transform parent, string content, int size, TextAnchor alignment, Color color,
            Vector2 anchor, Vector2 position, Vector2 box, FontStyle style = FontStyle.Bold, bool outline = true)
        {
            // The pivot follows the alignment, so `position` is where the aligned edge of the text sits.
            RectTransform rt = Rect(name, parent, anchor, anchor, PivotFor(alignment), position, box);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.65f);
                o.effectDistance = new Vector2(2.5f, -2.5f);
            }

            return text;
        }

        private static Vector2 PivotFor(TextAnchor alignment)
        {
            int column = (int)alignment % 3; // 0 left, 1 centre, 2 right
            int row = (int)alignment / 3;    // 0 upper, 1 middle, 2 lower
            return new Vector2(column * 0.5f, 1f - row * 0.5f);
        }

        public static Button CreateButton(string name, Transform parent, string label, Color color, Vector2 anchor, Vector2 position,
            Vector2 size, UnityAction onClick, int fontSize = 44)
        {
            RectTransform rt = Rect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
            Image image = CreateImage(rt, color, Rounded, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -6f);

            CreateText(name + "Label", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return button;
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Rounded" + radius,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float border = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }
    }
}
