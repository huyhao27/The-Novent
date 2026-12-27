using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Theme
{
    /// <summary>Gives a Selectable the four state sprites of one button family from the theme.</summary>
    [RequireComponent(typeof(Selectable))]
    [RequireComponent(typeof(Image))]
    [ExecuteAlways]
    public sealed class ThemedButton : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;

        [Tooltip("Sprite family, e.g. ButtonPrimary uses ButtonPrimary_Normal, _Hover, _Pressed and _Locked.")]
        [SerializeField] private string _family = "ButtonSecondary";

        [SerializeField] private ColorRole _color = ColorRole.Cell;

        [Tooltip("Colour of the flat button while hovered or focused, when the family has no art.")]
        [SerializeField] private ColorRole _hoverColor = ColorRole.Border;

        /// <summary>Which kind of button it looks like.</summary>
        public string Family => _family;

        private void Awake()
        {
            Apply();
        }

        public void SetFamily(string family, ColorRole color)
        {
            if (_family != family || _color != color)
            {
                _family = family;
                _color = color;
                Apply();
            }
        }

        public void Apply()
        {
            if (_theme == null)
            {
                return;
            }
            var selectable = GetComponent<Selectable>();
            var image = GetComponent<Image>();
            var normal = _theme.Sprite(_family + "_Normal");
            selectable.targetGraphic = image;
            image.sprite = normal;
            if (normal == null)
            {
                image.color = UnityEngine.Color.white;
                selectable.transition = Selectable.Transition.ColorTint;
                selectable.colors = FlatColors(selectable.colors);
                return;
            }
            image.color = UnityEngine.Color.white;
            image.type = normal.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            selectable.transition = Selectable.Transition.SpriteSwap;
            selectable.spriteState = new SpriteState
            {
                highlightedSprite = _theme.Sprite(_family + "_Hover"),
                selectedSprite = _theme.Sprite(_family + "_Hover"),
                pressedSprite = _theme.Sprite(_family + "_Pressed"),
                disabledSprite = _theme.Sprite(_family + "_Locked")
            };
        }

        private ColorBlock FlatColors(ColorBlock colors)
        {
            colors.normalColor = _theme.Color(_color);
            colors.highlightedColor = _theme.Color(_hoverColor);
            colors.selectedColor = _theme.Color(_hoverColor);
            colors.pressedColor = _theme.Color(ColorRole.Accent);
            colors.disabledColor = _theme.Color(ColorRole.Locked);
            colors.fadeDuration = 0f;
            return colors;
        }
    }
}
