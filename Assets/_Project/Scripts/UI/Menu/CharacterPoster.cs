using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CharacterPoster : MaskableGraphic
    {
        private const int Points = 32;
        private const float Radius = 20f;
        private const float Stroke = 4f;
        private Sprite _poster;
        private bool _isBorder;
        private bool _isSelected;
        private Color _accent;
        private float _pulse;

        public override Texture mainTexture => _poster != null ? _poster.texture : base.mainTexture;

        public static float Pulse(float age)
        {
            if (age < 0.2f)
            {
                return Mathf.Lerp(0, 0.3f, age / 0.2f);
            }
            return 0.55f - 0.25f * Mathf.Cos((age - 0.2f) * Mathf.PI / 2);
        }

        public void Bind(Sprite poster, bool isBorder)
        {
            _poster = poster;
            _isBorder = isBorder;
            raycastTarget = !isBorder;
            SetAllDirty();
        }

        public void SetLook(bool isSelected, Color accent, float pulse)
        {
            if (_isSelected == isSelected && _accent == accent && Mathf.Abs(_pulse - pulse) < 0.005f)
            {
                return;
            }
            _isSelected = isSelected;
            _accent = accent;
            _pulse = pulse;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (!_isBorder)
            {
                DrawPoster(mesh, rect);
                return;
            }
            Color edge = _isSelected ? Color.Lerp(MenuCanvas.Paper, _accent, 0.25f) : new Color32(77, 87, 134, 255);
            if (_isSelected)
            {
                var glow = _accent;
                glow.a = _pulse;
                var fade = glow;
                fade.a = 0;
                Band(mesh, rect, 44, 14, fade, glow);
                Band(mesh, rect, 14, 4, glow, _accent);
                Band(mesh, rect, 4, 0, _accent, _accent);
            }
            Band(mesh, rect, 0, -Stroke, edge, edge);
        }

        private void DrawPoster(VertexHelper mesh, Rect rect)
        {
            var light = _isSelected ? 1f : 0.75f;
            var tint = _poster != null ? new Color(light, light, light) : MenuCanvas.Ink;
            var uv = new Rect(0, 0, 1, 1);
            if (_poster != null)
            {
                var image = _poster.textureRect;
                var scale = Mathf.Max(rect.width / image.width, rect.height / image.height);
                var size = rect.size / scale;
                var extra = image.size - size;
                uv = new Rect((image.x + extra.x * 0.5f) / mainTexture.width,
                    (image.y + extra.y * 0.75f) / mainTexture.height, size.x / mainTexture.width, size.y / mainTexture.height);
            }
            mesh.AddVert(rect.center, tint, uv.center);
            for (var i = 0; i < Points; i++)
            {
                var point = Point(rect, i, 0);
                var unit = Rect.PointToNormalized(rect, point);
                mesh.AddVert(point, tint, Rect.NormalizedToPoint(uv, unit));
                mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % Points);
            }
        }

        private static void Band(VertexHelper mesh, Rect rect, float outer, float inner, Color a, Color b)
        {
            var first = mesh.currentVertCount;
            for (var i = 0; i < Points; i++)
            {
                mesh.AddVert(Point(rect, i, outer), a, Vector2.zero);
                mesh.AddVert(Point(rect, i, inner), b, Vector2.zero);
                var current = first + i * 2;
                var next = first + (i + 1) % Points * 2;
                mesh.AddTriangle(current, next, current + 1);
                mesh.AddTriangle(current + 1, next, next + 1);
            }
        }

        private static Vector2 Point(Rect rect, int index, float outset)
        {
            const int perCorner = Points / 4;
            var corner = index / perCorner;
            var angle = (corner + (index % perCorner) / (float)(perCorner - 1)) * (Mathf.PI / 2f);
            var center = new Vector2(corner is 0 or 3 ? rect.xMax - Radius : rect.xMin + Radius,
                corner < 2 ? rect.yMax - Radius : rect.yMin + Radius);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Radius + outset);
        }
    }
}
