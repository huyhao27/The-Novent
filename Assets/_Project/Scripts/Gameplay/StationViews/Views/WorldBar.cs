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
        private SpriteRenderer _threshold;
        private Vector2 _size;
        private float _value = -1f;

        public void Build(Vector2 size, bool hasGaugeFrame)
        {
            _size = size;
            transform.rotation = MarkerPlacement.Rotation;
            var back = MarkerSprites.Create("Back", transform, SortingOrder);
            back.color = s_back;
            back.transform.localScale = new Vector3(size.x + Border * 2f, size.y + Border * 2f, 1f);
            _fill = MarkerSprites.Create("Fill", transform, SortingOrder + 1);
            if (hasGaugeFrame)
            {
                var outline = MarkerSprites.Create("Outline", transform, SortingOrder - 1);
                outline.color = new Color32(113, 126, 166, 255);
                outline.transform.localScale = new Vector3(size.x + Border * 3f, size.y + Border * 4f, 1f);
                AddCap("Top Cap", size.y / 2f + Border, size.x);
                AddCap("Bottom Cap", -size.y / 2f - Border, size.x);
                _threshold = MarkerSprites.Create("Warning Threshold", transform, SortingOrder + 2);
                _threshold.color = new Color32(225, 233, 252, 255);
                _threshold.transform.localScale = new Vector3(size.x + Border * 5f, Border, 1f);
            }
            SetValue(0f);
        }

        private void AddCap(string name, float height, float width)
        {
            var cap = MarkerSprites.Create(name, transform, SortingOrder + 2);
            cap.color = new Color32(130, 142, 173, 255);
            cap.transform.localPosition = Vector3.up * height;
            cap.transform.localScale = new Vector3(width + Border * 4f, Border * 2f, 1f);
        }

        public void SetThreshold(float fraction)
        {
            if (_threshold != null)
            {
                _threshold.transform.localPosition = Vector3.up * ((Mathf.Clamp01(fraction) - 0.5f) * _size.y);
            }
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
