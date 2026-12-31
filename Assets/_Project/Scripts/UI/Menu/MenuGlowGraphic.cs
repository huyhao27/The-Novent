using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MenuGlowGraphic : MaskableGraphic
    {
        private const int Sides = 16;
        private static readonly Color s_energy = new Color32(127, 245, 224, 255);
        private static readonly Color s_spark = new Color32(191, 233, 255, 255);
        private static readonly Color s_flash = new Color32(150, 220, 255, 255);
        private MenuMotion _motion;
        private bool _isSparkLayer;

        public void Bind(MenuMotion motion, bool isSparkLayer)
        {
            _motion = motion;
            _isSparkLayer = isSparkLayer;
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_motion == null)
            {
                return;
            }
            if (_isSparkLayer)
            {
                DrawSparks(mesh);
                return;
            }
            Glow(mesh, new Vector2(1226, 588), new Vector2(34, 188), s_energy, 0.24f);
            Glow(mesh, new Vector2(1418, 588), new Vector2(16, 188), s_energy, 0.18f);
            for (var i = 0; i < MenuMotion.ParticleCount; i++)
            {
                var (position, size, alpha, isStreak) = _motion.Particle(i);
                if (alpha <= 0)
                {
                    continue;
                }
                if (isStreak)
                {
                    var ridge = position + Vector2.up * (size.y * 0.67f);
                    var bottom = position + Vector2.up * size.y;
                    Band(mesh, position, ridge, Vector2.right * (size.x / 2), s_energy, 0, alpha);
                    Band(mesh, ridge, bottom, Vector2.right * (size.x / 2), s_energy, alpha, 0);
                }
                else
                {
                    Glow(mesh, position, size, s_energy, alpha);
                }
            }
        }

        private void DrawSparks(VertexHelper mesh)
        {
            var first = _motion.Spark(0);
            if (first.Alpha > 0)
            {
                Glow(mesh, _motion.SparkOrigin, Vector2.one * 70, s_flash, 0.45f * first.Alpha);
            }
            for (var i = 0; i < MenuMotion.SparkCount; i++)
            {
                var (point, tail, alpha) = _motion.Spark(i);
                if (alpha > 0)
                {
                    Line(mesh, point, tail, alpha);
                }
            }
            if (!_motion.IsStill && _motion.SparkAge < 0.09f)
            {
                var point = _motion.SparkOrigin;
                var forward = _motion.SparkForward;
                var side = new Vector2(forward.y, -forward.x) * 0.6f;
                for (var i = 0; i < 3; i++)
                {
                    var next = point + (forward + (i == 1 ? -side : side)) * _motion.SparkLength;
                    Line(mesh, point, next, 0.9f);
                    point = next;
                }
            }
        }

        private static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float alpha)
        {
            var normal = Vector2.Perpendicular(to - from).normalized * 0.75f;
            Band(mesh, from, to, normal, s_spark, alpha, alpha);
        }

        private static void Band(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 normal, Color color, float startAlpha, float endAlpha)
        {
            var first = mesh.currentVertCount;
            Vertex(mesh, from - normal, color, startAlpha);
            Vertex(mesh, from + normal, color, startAlpha);
            Vertex(mesh, to + normal, color, endAlpha);
            Vertex(mesh, to - normal, color, endAlpha);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static void Glow(VertexHelper mesh, Vector2 center, Vector2 radii, Color color, float alpha)
        {
            var first = mesh.currentVertCount;
            Vertex(mesh, center, color, alpha);
            for (var i = 0; i < Sides; i++)
            {
                var angle = i * (2f * Mathf.PI / Sides);
                Vertex(mesh, center + Vector2.Scale(radii, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))), color, 0);
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % Sides);
            }
        }

        private static void Vertex(VertexHelper mesh, Vector2 point, Color color, float alpha)
        {
            color.a = alpha;
            mesh.AddVert(new Vector3(point.x, -point.y), color, Vector2.zero);
        }
    }
}
