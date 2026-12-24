using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>One short line with an optional icon and badge.</summary>
    public sealed class UiToast : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private ThemedText _text;
        [SerializeField] private Image _icon;
        [SerializeField] private ThemedImage _badge;

        public void Show(string text, string iconId, string badge, ColorRole color)
        {
            gameObject.SetActive(true);
            _text.Set(text);
            _text.SetColor(color);
            if (_icon != null)
            {
                var sprite = UiIcons.Find(_theme, iconId);
                _icon.sprite = sprite;
                _icon.gameObject.SetActive(sprite != null);
            }
            if (_badge != null)
            {
                _badge.gameObject.SetActive(badge != null);
                _badge.SetSprite(badge);
                _badge.SetColor(color);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
