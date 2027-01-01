using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>A picture, a name and a note at one spot of the map.</summary>
    public sealed class MapMarker : MonoBehaviour
    {
        private const float ChosenScale = 1.2f;
        // Of the picture: a node is a dot, not a symbol.
        private const float BoxScale = 0.4f;
        private const float OreScale = 0.3f;

        [SerializeField] private ThemedImage _picture;

        [Tooltip("Optional; the minimap has no room for names.")]
        [SerializeField] private ThemedText _name;
        [SerializeField] private ThemedText _note;
        private Image _playerImage;
        private Image _heading;

        /// <param name="isChosen">Picked with the arrow keys.</param>
        public void Show(in MapSignModel sign, Vector2 position, bool isChosen)
        {
            transform.localScale = Vector3.one * (isChosen ? ChosenScale : 1f);
            transform.localPosition = position;
            // Ore and boxes have no art: a flat square in a colour.
            var isDot = sign.Sign is MapSign.Container or MapSign.Ore;
            _picture.gameObject.SetActive(isDot || sign.Sprite != null);
            if (isDot || sign.Sprite != null)
            {
                _picture.SetSprite(sign.Sprite);
            }
            if (isDot)
            {
                _picture.SetColor(sign.Sign == MapSign.Container ? ColorRole.Accent : ColorRole.Cream);
            }
            _picture.transform.localScale = Vector3.one
                * (sign.Sign == MapSign.Container ? BoxScale : sign.Sign == MapSign.Ore ? OreScale : 1f);
            if (_name != null)
            {
                _name.SetOrHide(sign.Name);
                _name.SetColor(isChosen ? ColorRole.Accent : ColorRole.Text);
            }
            if (_note != null)
            {
                _note.SetOrHide(sign.IsNoteForChosen && !isChosen ? null : sign.Note);
            }
        }

        public void ShowPlayer(Sprite sprite, Sprite heading, Color tint, Vector2 position, float angle)
        {
            transform.localPosition = position;
            if (_playerImage == null)
            {
                _playerImage = _picture.GetComponent<Image>();
                var arrow = new GameObject("Heading", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)arrow.transform;
                rect.SetParent(_playerImage.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                _heading = arrow.GetComponent<Image>();
                _heading.raycastTarget = false;
            }
            _playerImage.sprite = sprite;
            _playerImage.color = sprite != null ? Color.white : tint;
            _heading.sprite = heading;
            _heading.enabled = heading != null;
            _heading.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
