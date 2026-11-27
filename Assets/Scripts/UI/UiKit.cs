using System;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>Кнопка UI: фон + подпись + обработчик и жёлтая подсветка при наведении.</summary>
    public class UiButtonView
    {
        public Image Background;
        public Text Caption;
        public UiInteractive Hit;
        public bool Interactable = true;
        Color _baseColor;
        int _baseFontSize;

        public UiButtonView(Image background, Text caption, UiInteractive hit)
        {
            Background = background;
            Caption = caption;
            Hit = hit;
            _baseColor = background.color;
            _baseFontSize = caption.fontSize;
            Hit.Enabled = () => Interactable;
            Hit.HoverEnter = delegate { SetHovered(true); };
            Hit.HoverExit = delegate { SetHovered(false); };
        }

        bool _hovered;

        void SetHovered(bool hovered)
        {
            _hovered = hovered;
            ApplyColors();
        }

        void ApplyColors()
        {
            if (!Interactable)
            {
                Background.color = Color.Lerp(_baseColor, UiTheme.Bg, 0.55f);
                Caption.color = UiTheme.Muted;
                return;
            }

            Background.color = _hovered
                ? Color.Lerp(_baseColor, UiTheme.Accent, 0.5f)
                : _baseColor;
            Caption.color = UiTheme.Text;
        }

        public void SetInteractable(bool value)
        {
            Interactable = value;
            ApplyColors();
        }

        public void SetColor(Color color)
        {
            _baseColor = color;
            ApplyColors();
        }

        public void SetCaption(string text)
        {
            Caption.text = text;
        }
    }

    /// <summary>
    /// Фабрика UI-элементов. Всё строится кодом: прототипу не нужны префабы и .asset файлы.
    /// Координаты — от верхнего левого угла родителя (1920×1080).
    /// </summary>
    public static class UiKit
    {
        static Font _font;
        static Sprite _white;
        static Sprite _rounded;
        static Sprite _circle;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);
                }
                return _font;
            }
        }

        public static Sprite White
        {
            get
            {
                if (_white == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(pixels);
                    tex.Apply();
                    _white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                }
                return _white;
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null) _rounded = BuildRounded(64, 18, 20);
                return _rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null) _circle = BuildCircle(64);
                return _circle;
            }
        }

        static Sprite BuildRounded(int size, float radius, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite BuildCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float radius = size * 0.5f - 1f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // --- Базовые элементы ---

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(100f, 100f);
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>Позиционирование от верхнего левого угла родителя.</summary>
        public static void SetRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = Node(name, parent);
            SetRect(rt, x, y, w, h);
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image Img(Transform parent, string name, float x, float y, float w, float h, Color color, bool rounded = true)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = rounded ? Rounded : White;
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Картинка-спрайт (без рамок, с сохранением пропорций).</summary>
        public static Image ImgSprite(Transform parent, string name, float x, float y, float w, float h,
                                     Sprite sprite, bool preserveAspect = true)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            img.color = Color.white;
            return img;
        }

        /// <summary>Портрет животного: цветная подложка + спрайт, если он есть.</summary>
        public static Image Portrait(Transform parent, string name, float x, float y, float w, float h,
                                     string animalId, Color fallbackColor)
        {
            UiKit.Img(parent, name + "Bg", x, y, w, h, Color.Lerp(fallbackColor, UiTheme.Bg, 0.45f));
            var sprite = GameArt.Animal(animalId);
            if (sprite == null) return null;
            return ImgSprite(parent, name, x, y, w, h, sprite, true);
        }

        public static Image CircleImg(Transform parent, string name, float x, float y, float size, Color color)
        {
            var rt = Rect(parent, name, x, y, size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Circle;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, float x, float y, float w, float h,
                                 int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.fontStyle = style;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = true;
            return label;
        }

        /// <summary>Тёмная тень под текстом — чтобы надпись читалась поверх любого фона.</summary>
        public static void AddShadow(Text label, float alpha = 0.85f)
        {
            if (label == null) return;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        /// <summary>Золото в шапке: иконка + сумма. Возвращает текст суммы для обновления.</summary>
        public static Text GoldCounter(Transform parent, string name, float right, float top, float height, int fontSize = 30)
        {
            const float gap = 8f;
            const float textWidth = 220f;
            Sprite icon = GameArt.Gold;
            float textX = right - textWidth;

            if (icon != null)
            {
                float iconX = right - textWidth - (height + gap);
                ImgSprite(parent, name + "Icon", iconX, top, height, height, icon, true);
            }

            var value = Label(parent, name, "0", textX, top, textWidth, height, fontSize,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            AddShadow(value);
            return value;
        }

        /// <summary>Полоска: возвращает заливку (fillAmount).</summary>
        public static Image Bar(Transform parent, string name, float x, float y, float w, float h, Color background, Color fill)
        {
            var bg = Img(parent, name, x, y, w, h, background, false);
            var fillRt = Rect(bg.transform, "Fill", 0f, 0f, w, h);
            var fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = White;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 1f;
            fillImg.color = fill;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        public static void SetBar(Image fill, float value)
        {
            if (fill == null) return;
            fill.fillAmount = Mathf.Clamp01(value);
        }

        public static UiButtonView Button(Transform parent, string caption, float x, float y, float w, float h,
                                          Color background, Action onClick, int fontSize = 26, Color? textColor = null,
                                          bool rounded = true)
        {
            var img = Img(parent, "Button_" + caption, x, y, w, h, background, rounded);
            var label = Label(img.transform, "Caption", caption, 10f, 4f, w - 20f, h - 8f, fontSize,
                textColor ?? UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            var hit = img.gameObject.AddComponent<UiInteractive>();
            hit.Click = onClick;
            return new UiButtonView(img, label, hit);
        }

        public static void SetActive(Component component, bool active)
        {
            if (component != null) component.gameObject.SetActive(active);
        }
    }
}
