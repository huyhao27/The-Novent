using Novent.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    internal sealed class MenuCanvas
    {
        public const float Width = 1920f;
        public const float Height = 1080f;
        public static readonly Color Ink = new Color32(11, 12, 31, 255);
        public static readonly Color Paper = new Color32(249, 244, 232, 255);
        public static readonly Color Accent = new Color32(255, 165, 40, 255);

        private readonly RectTransform _viewport;
        private readonly RectTransform _art;
        private readonly TMP_FontAsset _font;
        private readonly TMP_FontAsset _boldFont;
        private readonly UiSettings _settings;
        private Vector2 _lastSize;

        public MenuCanvas(RectTransform viewport, UiSettings settings, string picture, bool isDark)
        {
            _viewport = viewport;
            _settings = settings;
            var legacy = viewport.Find("Frame");
            var logoNode = legacy != null ? legacy.Find("Logo") : null;
            var logoImage = logoNode != null ? logoNode.GetComponent<Image>() : null;
            Logo = logoImage != null ? logoImage.sprite : null;
            var backdrop = viewport.Find("Backdrop");
            var themed = backdrop != null ? backdrop.GetComponent<ThemedImage>() : null;
            Theme = themed != null ? themed.Theme : null;
            _font = Theme != null ? Theme.Text(TextStyle.Body).Font : null;
            _boldFont = Theme != null ? Theme.Text(TextStyle.Title).Font : null;
            if (legacy != null)
            {
                legacy.gameObject.SetActive(false);
            }

            _art = Rect(viewport, "Artwork", 0, 0, Width, Height);
            var image = Image(_art, "Background", new Rect(0, 0, Width, Height), UiIcons.Find(Theme, picture), Ink);
            image.color = image.sprite != null ? Color.white : Ink;
            if (isDark)
            {
                Image(_art, "Scrim", new Rect(0, 0, Width, Height), null, new Color32(19, 20, 54, 199));
            }
            Frame = Rect(viewport, "Menu", 0, 0, Width, Height);
            Fit();
        }

        public RectTransform Art => _art;
        public RectTransform Frame { get; }
        public UiTheme Theme { get; }
        public Sprite Logo { get; }

        public void Fit()
        {
            var size = _viewport.rect.size;
            if (size == _lastSize)
            {
                return;
            }
            _lastSize = size;
            var cover = MenuMotion.ArtBounds(size);
            _art.localScale = Vector3.one * (cover.width / Width);
            _art.anchoredPosition = new Vector2(cover.x, -cover.y);

            var scale = Mathf.Min(size.x / Width, size.y / Height);
            Frame.localScale = Vector3.one * scale;
            Frame.anchoredPosition = new Vector2((size.x - Width * scale) / 2f, -(size.y - Height * scale) / 2f);
        }

        public TextMeshProUGUI Label(Transform parent, string name, Rect bounds, string value, float size,
            TextAlignmentOptions alignment, bool isBold = false)
        {
            var text = Rect(parent, name, bounds.x, bounds.y, bounds.width, bounds.height).gameObject.AddComponent<TextMeshProUGUI>();
            var font = isBold && _boldFont != null ? _boldFont : _font;
            if (font != null)
            {
                text.font = font;
            }
            text.fontSize = _settings.TextSize(size);
            text.fontStyle = isBold && _boldFont == null ? FontStyles.Bold : FontStyles.Normal;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Paper;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        public static Image Image(Transform parent, string name, Rect bounds, Sprite sprite, Color color)
        {
            var image = Rect(parent, name, bounds.x, bounds.y, bounds.width, bounds.height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static MenuButton Button(RectTransform root, Graphic hit)
        {
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<MenuButton>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            UiSounds.Attach(root.gameObject);
            return button;
        }
    }
}
