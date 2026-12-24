using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    public sealed class WorldBar : MonoBehaviour, IWorldBar
    {
        private const int SortingOrder = 20;

        private static readonly Color s_back = new(0.1f, 0.08f, 0.2f, 0.85f);

        // Dark border around the fill, in u.
        private const float Border = 0.04f;

        private SpriteRenderer _fill;
        private Vector2 _size;
        private float _value = -1f;

        public void Build(Vector2 size)
        {
            _size = size;
            transform.rotation = MarkerPlacement.Rotation;
            var back = MarkerSprites.Create("Back", transform, SortingOrder);
            back.color = s_back;
            back.transform.localScale = new Vector3(size.x + Border * 2f, size.y + Border * 2f, 1f);
            _fill = MarkerSprites.Create("Fill", transform, SortingOrder + 1);
            SetValue(0f);
        }

        public void SetValue(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (Mathf.Approximately(fraction, _value))
            {
                return;
            }
            _value = fraction;
            var isVertical = _size.y > _size.x;
            var length = (isVertical ? _size.y : _size.x) * fraction;
            var shift = (length - (isVertical ? _size.y : _size.x)) * 0.5f;
            _fill.transform.localPosition = isVertical ? new Vector3(0f, shift, 0f) : new Vector3(shift, 0f, 0f);
            _fill.transform.localScale = isVertical ? new Vector3(_size.x, length, 1f) : new Vector3(length, _size.y, 1f);
        }

        public void SetColor(Color color)
        {
            _fill.color = color;
        }

        public void SetPosition(Vector2 plane, float height)
        {
            transform.position = MarkerPlacement.InFront(plane, height);
        }

        public void SetVisible(bool isVisible)
        {
            if (gameObject.activeSelf != isVisible)
            {
                gameObject.SetActive(isVisible);
            }
        }

        public void Release()
        {
            Destroy(gameObject);
        }
    }
}
