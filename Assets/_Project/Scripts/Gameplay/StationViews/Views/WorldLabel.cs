using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    public sealed class WorldLabel : MonoBehaviour, IWorldLabel
    {
        private const int SortingOrder = 30;

        // Pixels per letter: sharp at the closest zoom without filling the font texture.
        private const int FontPixels = 64;

        // TextMesh draws a letter of n font pixels n / 10 u high at character size 1.
        private const float PixelsPerUnit = 10f;

        private TextMesh _text;
        private MeshRenderer _renderer;

        public void Build(Font font, float size)
        {
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = font.material;
            _renderer.sortingOrder = SortingOrder;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _text = gameObject.AddComponent<TextMesh>();
            _text.font = font;
            _text.fontSize = FontPixels;
            _text.characterSize = size * PixelsPerUnit / FontPixels;
            _text.anchor = TextAnchor.MiddleCenter;
            _text.alignment = TextAlignment.Center;
            transform.rotation = MarkerPlacement.Rotation;
        }

        public void SetText(string text)
        {
            if (_text.text != text)
            {
                _text.text = text;
            }
        }

        public void SetColor(Color color)
        {
            if (_text.color != color)
            {
                _text.color = color;
            }
        }

        public void SetPosition(Vector2 plane, float height)
        {
            transform.position = MarkerPlacement.InFront(plane, height);
        }

        public void SetVisible(bool isVisible)
        {
            _renderer.enabled = isVisible;
        }

        public void Release()
        {
            Destroy(gameObject);
        }
    }
}
