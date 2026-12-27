using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Port
{
    /// <summary>Draws the signal of one module as a line across its rect.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SignalWave : MaskableGraphic
    {
        private const float Step = 3f;
        private const float Margin = 4f;

        [SerializeField, Min(0.5f)] private float _lineWidth = 4f;

        private int _module;
        private bool _isFaulty;

        public void Show(int module, bool isFaulty)
        {
            if (module == _module && isFaulty == _isFaulty)
            {
                return;
            }
            _module = module;
            _isFaulty = isFaulty;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var last = At(Margin);
            for (var x = Margin + Step; x <= SignalPattern.Width - Margin + 0.01f; x += Step)
            {
                var next = At(x);
                AddLine(mesh, last, next);
                last = next;
            }
        }

        private Vector2 At(float x)
        {
            var area = GetPixelAdjustedRect();
            return new Vector2(
                area.xMin + x / SignalPattern.Width * area.width,
                area.center.y + SignalPattern.HeightAt(_module, x, _isFaulty) / SignalPattern.Reach * area.height * 0.5f);
        }

        private void AddLine(VertexHelper mesh, Vector2 from, Vector2 to)
        {
            var along = (to - from).normalized * (_lineWidth * 0.5f);
            var side = new Vector2(-along.y, along.x);
            // A little longer at both ends, so the bends have no gaps.
            var start = from - along * 0.5f;
            var end = to + along * 0.5f;
            var first = mesh.currentVertCount;
            mesh.AddVert(start + side, color, Vector2.zero);
            mesh.AddVert(end + side, color, Vector2.zero);
            mesh.AddVert(end - side, color, Vector2.zero);
            mesh.AddVert(start - side, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
