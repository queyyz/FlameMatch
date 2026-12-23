using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlameMatch
{
    /// <summary>A small panel kit. Positions are pixels from the top left of a 1920 x 1080 page.</summary>
    public static class Ui
    {
        public static readonly Color Paper = Hex("#FFF8EC");
        public static readonly Color Card = Hex("#FFFFFF");
        public static readonly Color Ink = Hex("#22303C");
        public static readonly Color Soft = Hex("#5D6B78");
        public static readonly Color Ember = Hex("#E4572E");
        public static readonly Color Good = Hex("#1E8A5A");
        public static readonly Color Bad = Hex("#C0392B");
        public static readonly Color Line = Hex("#EADFCB");

        private static Font font;
        private static Sprite rounded;

        public static Color Hex(string html, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(html, out Color c);
            c.a = alpha;
            return c;
        }

        public static RectTransform Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            var image = new GameObject("Box", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = Rounded();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.5f;
            image.color = color;
            image.raycastTarget = false;
            return Place(image.rectTransform, x, y, w, h);
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var label = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            if (font == null) font = Resources.Load<Font>("Fonts/Sarabun-Regular"); // the same Thai text on every device
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            Place(label.rectTransform, x, y, w, h);
            return label;
        }

        private static RectTransform Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static Sprite Rounded()
        {
            if (rounded != null) return rounded;
            const int size = 64;
            const float radius = 24f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - (x + 0.5f), x + 0.5f - (size - radius), 0f);
                    float dy = Mathf.Max(radius - (y + 0.5f), y + 0.5f - (size - radius), 0f);
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            texture.Apply();
            rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            return rounded;
        }
    }

    /// <summary>
    /// One full page with its buttons. Buttons are hit-tested against the pointer directly and react to the
    /// press itself, so a click shorter than a frame is never lost and a headset ray works the same way.
    /// </summary>
    public sealed class Page
    {
        private sealed class Button
        {
            public RectTransform Rect;
            public Image Image;
            public Color Color;
            public Action Clicked;
        }

        private readonly List<Button> buttons = new List<Button>();
        public RectTransform Root { get; }

        public Page(Transform canvas, string name)
        {
            Root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            Root.SetParent(canvas, false);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = new Vector2(1920f, 1080f);
        }

        public bool Visible { get => Root.gameObject.activeSelf; set => Root.gameObject.SetActive(value); }

        public RectTransform AddButton(Transform parent, string name, string text, float x, float y, float w, float h, Color color, Action clicked, int size = 34)
        {
            RectTransform box = Ui.Box(parent, x, y, w, h, color);
            box.name = name;
            if (!string.IsNullOrEmpty(text)) Ui.Label(box, text, 10, 0, w - 20, h - 4, size, Color.white, TextAnchor.MiddleCenter);
            buttons.Add(new Button { Rect = box, Image = box.GetComponent<Image>(), Color = color, Clicked = clicked });
            return box;
        }

        /// <summary><paramref name="point"/> is a world position on the canvas; null when nothing points at it.</summary>
        public bool Point(Vector3? point, bool pressed)
        {
            Button hit = null;
            foreach (Button b in buttons)
            {
                bool over = point.HasValue && b.Rect.gameObject.activeInHierarchy && b.Rect.rect.Contains(b.Rect.InverseTransformPoint(point.Value));
                b.Image.color = over ? Color.Lerp(b.Color, Color.black, 0.14f) : b.Color;
                if (over) hit = b;
            }
            if (hit == null || !pressed) return false;
            hit.Clicked();
            return true;
        }
    }
}
