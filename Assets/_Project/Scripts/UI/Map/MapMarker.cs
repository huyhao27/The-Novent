using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>A picture, a name and a note at one spot of the map.</summary>
    public sealed class MapMarker : MonoBehaviour
    {
        private const float ChosenScale = 1.2f;

        [SerializeField] private ThemedImage _picture;

        [Tooltip("Optional; the minimap has no room for names.")]
        [SerializeField] private ThemedText _name;
        [SerializeField] private ThemedText _note;

        /// <param name="isChosen">Picked with the arrow keys.</param>
        public void Show(in MapSignModel sign, Vector2 position, bool isChosen)
        {
            transform.localScale = Vector3.one * (isChosen ? ChosenScale : 1f);
            transform.localPosition = position;
            _picture.gameObject.SetActive(sign.Sprite != null);
            if (sign.Sprite != null)
            {
                _picture.SetSprite(sign.Sprite);
            }
            if (_name != null)
            {
                _name.SetOrHide(sign.Name);
                _name.SetColor(isChosen ? ColorRole.Accent : ColorRole.Text);
            }
            if (_note != null)
            {
                _note.SetOrHide(sign.Note);
            }
        }

        public void ShowPlayer(string sprite, ColorRole color, Vector2 position, float angle)
        {
            transform.localPosition = position;
            _picture.SetSprite(sprite);
            _picture.SetColor(color);
            _picture.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
