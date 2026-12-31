using Novent.UI.Theme;
using UnityEngine;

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
