using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    /// <summary>A small regular shape, filled or as an outline.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MenuSign : MaskableGraphic
    {
        private int _corners = 3;
        private float _turn;
        private float _stroke;

        /// <param name="center">From the upper left corner of the parent, y down.</param>
        /// <param name="turn">Direction of the first corner in degrees, 0 = right.</param>
        /// <param name="stroke">Width of the outline; 0 fills the shape.</param>
        public static MenuSign Add(Transform parent, string name, Vector2 center, float radius, int corners, float turn, float stroke, Color color)
        {
            var rect = MenuCanvas.Rect(parent, name, center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            var sign = rect.gameObject.AddComponent<MenuSign>();
            sign._corners = corners;
            sign._turn = turn;
            sign._stroke = stroke;
            sign.color = color;
            sign.raycastTarget = false;
            return sign;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var radius = rect.width / 2f;
            // Along a corner the stroke is longer than across an edge.
            var inner = _stroke > 0f ? Mathf.Max(0f, radius - _stroke / Mathf.Cos(Mathf.PI / _corners)) : 0f;
            for (var i = 0; i < _corners; i++)
            {
                var angle = (_turn + i * 360f / _corners) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + direction * radius, color, Vector2.zero);
                mesh.AddVert(rect.center + direction * inner, color, Vector2.zero);
                var next = (i + 1) % _corners * 2;
                mesh.AddTriangle(i * 2, next, i * 2 + 1);
                mesh.AddTriangle(i * 2 + 1, next, next + 1);
            }
        }
    }
}
