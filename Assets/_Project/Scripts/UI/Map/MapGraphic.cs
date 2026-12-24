using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>Draws MapShapes as one UI mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapGraphic : MaskableGraphic
    {
        private MapShapes _shapes;

        public void Show(MapShapes shapes)
        {
            _shapes = shapes;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_shapes == null)
            {
                return;
            }
            for (var i = 0; i < _shapes.Points.Count; i++)
            {
                mesh.AddVert(_shapes.Points[i], _shapes.Colors[i] * color, Vector2.zero);
            }
            for (var i = 0; i + 2 < _shapes.Indices.Count; i += 3)
            {
                mesh.AddTriangle(_shapes.Indices[i], _shapes.Indices[i + 1], _shapes.Indices[i + 2]);
            }
        }
    }
}
