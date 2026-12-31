using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    public sealed class WorldLabel : MonoBehaviour, IWorldLabel
    {
        private const int SortingOrder = 30;

        // Pixels per letter: sharp at the closest zoom without filling the font texture.
        public const int FontPixels = 64;

        // TextMesh draws a letter of n font pixels n / 10 u high at character size 1.
        private const float PixelsPerUnit = 10f;

        // Of the plate, in capital letter heights.
        private const float PlateMargin = 0.55f;
        private const float PlateCut = 0.6f;
        private const float PlateEdge = 0.06f;

        // A mesh hands its colours to the shader as they are, so they must be linear already.
        private static readonly Color s_plate = ((Color)new Color32(0x1B, 0x20, 0x54, 0xF2)).linear;
        private static readonly Color s_plateEdge = ((Color)new Color32(0x4A, 0x57, 0x96, 0xFF)).linear;

        private TextMesh _text;
        private float _size;
        private MeshRenderer _plate;
        private Mesh _plateMesh;
        private Bounds _plateOf;
        private MeshRenderer _renderer;

        public void Build(Font font, float size, bool hasPlate, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            _size = size;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = font.material;
            _renderer.sortingOrder = SortingOrder;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _text = gameObject.AddComponent<TextMesh>();
            _text.font = font;
            _text.fontSize = FontPixels;
            _text.characterSize = size * PixelsPerUnit / FontPixels;
            _text.anchor = anchor;
            _text.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            transform.rotation = MarkerPlacement.Rotation;
            if (hasPlate)
            {
                _plateMesh = new Mesh { name = "Plate" };
                var plate = new GameObject("Plate");
                plate.transform.SetParent(transform, false);
                plate.AddComponent<MeshFilter>().sharedMesh = _plateMesh;
                _plate = plate.AddComponent<MeshRenderer>();
                _plate.sharedMaterial = MarkerSprites.Material;
                _plate.sortingOrder = SortingOrder - 1;
                _plate.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // The letters are measured only once their font texture is there, so the plate follows them.
        private void LateUpdate()
        {
            if (_plate != null && _renderer.enabled && _renderer.localBounds != _plateOf)
            {
                _plateOf = _renderer.localBounds;
                DrawPlate(_plateOf);
            }
        }

        // A box with its upper right corner cut off, a line round it (theChu in tram/ve.mjs of web 164).
        private void DrawPlate(Bounds text)
        {
            var corners = new Vector3[10];
            var colors = new Color[10];
            for (var layer = 0; layer < 2; layer++)
            {
                var grow = layer == 0 ? PlateEdge * _size : 0f;
                var half = (Vector2)text.extents + Vector2.one * (PlateMargin * _size + grow);
                half.y -= PlateMargin * _size * 0.4f;
                var cut = PlateCut * _size;
                var center = (Vector2)text.center;
                var first = layer * 5;
                corners[first] = center + new Vector2(-half.x, -half.y);
                corners[first + 1] = center + new Vector2(-half.x, half.y);
                corners[first + 2] = center + new Vector2(half.x - cut, half.y);
                corners[first + 3] = center + new Vector2(half.x, half.y - cut);
                corners[first + 4] = center + new Vector2(half.x, -half.y);
                for (var i = 0; i < 5; i++)
                {
                    colors[first + i] = layer == 0 ? s_plateEdge : s_plate;
                }
            }

            _plateMesh.Clear();
            _plateMesh.vertices = corners;
            _plateMesh.colors = colors;
            _plateMesh.uv = new Vector2[corners.Length];
            _plateMesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 5, 6, 7, 5, 7, 8, 5, 8, 9 };
            _plateMesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(_plateMesh);
            }
            else
            {
                DestroyImmediate(_plateMesh);
            }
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
            if (_plate != null)
            {
                _plate.enabled = isVisible;
            }
        }

        public void Release()
        {
            Destroy(gameObject);
        }
    }
}
