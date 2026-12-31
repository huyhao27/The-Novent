using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Theme
{
    /// <summary>
    /// An Image that takes its frame and colour from the theme. With art the sprite is shown as drawn;
    /// without it the graphic is a flat shape in its colour role, so gray-box screens stay readable.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [ExecuteAlways]
    public sealed class ThemedImage : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;

        [Tooltip("Sprite name in the theme. Empty = always a flat colour.")]
        [SerializeField] private string _sprite;

        [Tooltip("Colour when there is no sprite.")]
        [SerializeField] private ColorRole _color = ColorRole.Panel;

        [Tooltip("Colour the sprite too, for plain white shapes such as rings.")]
        [SerializeField] private bool _isTinted;

        private Image _image;

        public UiTheme Theme => _theme;

        private void Awake()
        {
            Apply();
        }

        public void SetSprite(string spriteName)
        {
            if (_sprite != spriteName)
            {
                _sprite = spriteName;
                Apply();
            }
        }

        public void SetColor(ColorRole role)
        {
            if (_color != role)
            {
                _color = role;
                Apply();
            }
        }

        public void Apply()
        {
            if (_theme == null)
            {
                return;
            }
            if (_image == null)
            {
                _image = GetComponent<Image>();
            }
            var sprite = _theme.Sprite(_sprite);
            _image.color = _theme.Color(sprite != null && !_isTinted ? ColorRole.White : _color);
            // An Image without a sprite ignores its fill amount and would always look full.
            _image.sprite = sprite == null && _image.type == Image.Type.Filled ? _theme.Sprite(UiTheme.FlatSprite) : sprite;
            if (sprite != null && _image.type is not (Image.Type.Filled or Image.Type.Tiled))
            {
                _image.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }
        }
    }
}
