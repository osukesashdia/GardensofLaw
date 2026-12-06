// Builds uGUI objects from code so the scene needs no manual setup.
// Coordinates: (x, y) = top-left corner inside the parent, y grows DOWN (like a web page).
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public static class UIFactory
    {
        static Font font;
        static Sprite circle, rounded;

        static Font fun;
        /// <summary>A playful, hand-written-looking font for titles (falls back to the normal font).</summary>
        public static Font Fun
        {
            get
            {
                if (fun != null) return fun;
                try { fun = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Print", "Comic Sans MS", "Chalkboard SE", "Marker Felt", "Arial Rounded MT Bold" }, 40); }
                catch { fun = null; }
                if (fun == null) fun = Font;
                return fun;
            }
        }

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        // ---------- procedural sprites (no image files needed) ----------

        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[S * S];
                float r = S / 2f - 1f;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                        px[y * S + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        /// <summary>Soft round glow (alpha fades to the edge).</summary>
        static Sprite glow;
        public static Sprite Glow
        {
            get
            {
                if (glow != null) return glow;
                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                        float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = Mathf.Pow(1f - d, 2f);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                glow = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                return glow;
            }
        }

        /// <summary>Rounded rectangle, 9-sliced so it stretches cleanly.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int S = 64, R = 20;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, R, S - R);
                        float cy = Mathf.Clamp(y + 0.5f, R, S - R);
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(R - d + 0.5f) * 255);
                        px[y * S + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(R + 2, R + 2, R + 2, R + 2));
                return rounded;
            }
        }

        // ---------- layout ----------

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, x, y, w, h);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Fill(rt);
            return rt;
        }

        public static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        // ---------- widgets ----------

        public static Image Img(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite = null)
        {
            var rt = Rect(parent, name, x, y, w, h);
            return AddImage(rt.gameObject, color, sprite);
        }

        public static Image AddImage(GameObject go, Color color, Sprite sprite)
        {
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite == Rounded) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Txt(Transform parent, string name, float x, float y, float w, float h, string text,
            int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string name, float x, float y, float w, float h,
            string label, Color color, Color labelColor, UnityAction onClick)
        {
            var img = Img(parent, name, x, y, w, h, color, Rounded);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1, 1, 1, 0.25f);
            b.colors = cb;
            var t = Txt(img.transform, "Label", 0, 0, w, h, label, 26, labelColor, TextAnchor.MiddleCenter, true);
            Fill(t.rectTransform);
            if (!string.IsNullOrEmpty(label)) FitLabel(t, w - 16, 26);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static Slider Sld(Transform parent, string name, float x, float y, float w, float h,
            float min, float max, float value, Color fillColor)
        {
            var root = Rect(parent, name, x, y, w, h);
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = AddImage(Stretch(root, "Background").gameObject, Palette.CodeBg, Rounded);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = new Vector2(0, 0.3f);
            bgRt.anchorMax = new Vector2(1, 0.7f);

            var fillArea = Stretch(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0, 0.3f);
            fillArea.anchorMax = new Vector2(1, 0.7f);
            fillArea.offsetMin = new Vector2(4, 0);
            fillArea.offsetMax = new Vector2(-4, 0);
            var fill = AddImage(Stretch(fillArea, "Fill").gameObject, fillColor, Rounded);

            var handleArea = Stretch(root, "Handle Slide Area");
            handleArea.offsetMin = new Vector2(h * 0.4f, 0);
            handleArea.offsetMax = new Vector2(-h * 0.4f, 0);
            var handleRt = Stretch(handleArea, "Handle");
            handleRt.sizeDelta = new Vector2(h * 0.8f, -h * 0.2f);
            var handle = AddImage(handleRt.gameObject, Palette.Moonlight, Circle);
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = true;
            slider.value = value;
            var cb = slider.colors;
            cb.disabledColor = new Color(1, 1, 1, 0.35f);
            slider.colors = cb;
            return slider;
        }

        public static InputField Inp(Transform parent, string name, float x, float y, float w, float h,
            string placeholder, int fontSize)
        {
            var bg = Img(parent, name, x, y, w, h, Palette.Bubble, Rounded);
            bg.raycastTarget = true;
            var field = bg.gameObject.AddComponent<InputField>();

            var text = Txt(bg.transform, "Text", 0, 0, w, h, "", fontSize, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            Fill(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(14, 0);
            text.rectTransform.offsetMax = new Vector2(-14, 0);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var ph = Txt(bg.transform, "Placeholder", 0, 0, w, h, placeholder, fontSize, Palette.Dim, TextAnchor.MiddleLeft);
            Fill(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(14, 0);
            ph.rectTransform.offsetMax = new Vector2(-14, 0);
            ph.fontStyle = FontStyle.Italic;

            field.textComponent = text;
            field.placeholder = ph;
            field.targetGraphic = bg;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Palette.Moonlight;
            field.customCaretColor = true;
            field.selectionColor = Palette.A(Palette.LawBlue, 0.4f);
            return field;
        }


        /// <summary>Multi-line text box (Level 3 code). Text is typed at the top-left.</summary>
        public static InputField InpMulti(Transform parent, string name, float x, float y, float w, float h,
            string placeholder, int fontSize)
        {
            var bg = Img(parent, name, x, y, w, h, Palette.Bubble, Rounded);
            bg.raycastTarget = true;
            var field = bg.gameObject.AddComponent<InputField>();

            var text = Txt(bg.transform, "Text", 0, 0, w, h, "", fontSize, Palette.Moonlight, TextAnchor.UpperLeft);
            Fill(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12, 12);
            text.rectTransform.offsetMax = new Vector2(-12, -12);
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var ph = Txt(bg.transform, "Placeholder", 0, 0, w, h, placeholder, fontSize, Palette.Dim, TextAnchor.UpperLeft);
            Fill(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(12, 12);
            ph.rectTransform.offsetMax = new Vector2(-12, -12);
            ph.fontStyle = FontStyle.Italic;
            ph.verticalOverflow = VerticalWrapMode.Overflow;

            field.textComponent = text;
            field.placeholder = ph;
            field.targetGraphic = bg;
            field.lineType = InputField.LineType.MultiLineNewline;
            field.caretColor = Palette.Moonlight;
            field.customCaretColor = true;
            field.selectionColor = Palette.A(Palette.LawBlue, 0.4f);
            return field;
        }

        /// <summary>Width in px of one line of text in the game font.</summary>
        public static float TextWidth(string text, int size, bool bold, Font f = null)
        {
            var settings = new TextGenerationSettings
            {
                font = f != null ? f : Font, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                scaleFactor = 1f, richText = true, generationExtents = new Vector2(4000, 200),
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
                pivot = Vector2.zero, color = Color.white, lineSpacing = 1f
            };
            var gen = new TextGenerator();
            return gen.GetPreferredWidth(text, settings);
        }

        /// <summary>Height in px of wrapped text at a given width (to size boxes so nothing overlaps).</summary>
        public static float TextHeight(string text, int size, float width, bool bold = false, float lineSpacing = 1f)
        {
            var settings = new TextGenerationSettings
            {
                font = Font, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                scaleFactor = 1f, richText = true, generationExtents = new Vector2(width, 4000),
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                pivot = Vector2.zero, color = Color.white, lineSpacing = lineSpacing
            };
            return new TextGenerator().GetPreferredHeight(text, settings);
        }

        /// <summary>Shrink a one-line label until it fits its width (never wrap a short label).</summary>
        public static void FitLabel(Text t, float maxWidth, int maxSize)
        {
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            int size = maxSize;
            bool bold = t.fontStyle == FontStyle.Bold;
            while (size > 14 && TextWidth(t.text, size, bold, t.font) > maxWidth) size--;
            t.fontSize = size;
        }

        public static void SetActive(Component c, bool on) { if (c != null) c.gameObject.SetActive(on); }
    }
}
