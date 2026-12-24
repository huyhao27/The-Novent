using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>A picture, a name and a note at one spot of the map.</summary>
    public sealed class MapMarker : MonoBehaviour
    {
        [SerializeField] private ThemedImage _picture;

        [Tooltip("Optional; the minimap has no room for names.")]
        [SerializeField] private ThemedText _name;
        [SerializeField] private ThemedText _note;

        public void Show(in MapSignModel sign, Vector2 position)
        {
            transform.localPosition = position;
            _picture.gameObject.SetActive(sign.Sprite != null);
            if (sign.Sprite != null)
            {
                _picture.SetSprite(sign.Sprite);
            }
            if (_name != null)
            {
                _name.SetOrHide(sign.Name);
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
