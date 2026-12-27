using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Draws flat inked shapes the way they lie on the screen: x right, y up, in u. All of one drawing lies
    /// at one depth, in front of everything solid.
    /// </summary>
    public sealed class ScreenPen
    {
        public const float FullTurn = Mathf.PI * 2f;

        /// <summary>Outline of every shape, the ink of the paintings.</summary>
        public static readonly Color Ink = new Color32(26, 20, 64, 255);

        private const int DiscSides = 14;
        private const float HaloMiddle = 0.45f;
        private const float HaloAlpha = 0.3f;
        private const float HaloMiddleAlpha = 0.1f;

        private ShapeBatch _batch;
        private float _depth;

        /// <summary>Opacity of everything drawn next, 0–1.</summary>
        public float Alpha { get; set; }

        /// <summary>False leaves the outlines out: light has none.</summary>
        public bool HasInk { get; set; } = true;

        public static Vector2 ToScreen(Vector3 world)
        {
            return new Vector2(Vector3.Dot(world, IsoView.Right), Vector3.Dot(world, IsoView.Up));
        }

        /// <param name="world">Any point of the thing drawn.</param>
        public void Begin(ShapeBatch batch, Vector3 world, float alpha)
        {
            _batch = batch;
            _depth = Vector3.Dot(world, IsoView.Forward) + ShapeBatch.OnTop;
            Alpha = alpha;
        }

        public void Line(Vector2 from, Vector2 to, float width, Color color)
        {
            Taper(from, to, width, width, color);
        }

        public void Taper(Vector2 from, Vector2 to, float fromWidth, float toWidth, Color color)
        {
            var side = Side(from, to);
            Quad(from + side * (fromWidth / 2f), to + side * (toWidth / 2f), to - side * (toWidth / 2f), from - side * (fromWidth / 2f), color);
        }

        /// <summary>A stroke with a round head, an ink edge and, if asked, a white core.</summary>
        public void Stroke(Vector2 head, Vector2 tail, float headWidth, float tailWidth, Color color, bool hasCore, float ink)
        {
            const float Core = 0.42f;
            Drop(head, tail, headWidth + ink, tailWidth + ink, Ink);
            Drop(head, tail, headWidth, tailWidth, color);
            if (hasCore)
            {
                Drop(head, tail, headWidth * Core, tailWidth * Core, Color.white);
            }
        }

        /// <summary>An even line with ink on both sides.</summary>
        public void Wire(Vector2 from, Vector2 to, float width, Color color, bool hasCore)
        {
            Line(from, to, width + Mathf.Max(0.0185f, width * 0.5f), Ink);
            Line(from, to, width, color);
            if (hasCore)
            {
                Line(from, to, width * 0.4f, Color.white);
            }
        }

        public void Disc(Vector2 center, float radius, Color color)
        {
            Ellipse(center, new Vector2(radius, radius), 0f, color);
        }

        public void Dot(Vector2 center, float radius, float ink, Color color, float core)
        {
            Disc(center, radius + ink, Ink);
            Disc(center, radius, color);
            Disc(center, core, Color.white);
        }

        public void Ellipse(Vector2 center, Vector2 radii, float turn, Color color)
        {
            var along = Way(turn);
            var across = new Vector2(-along.y, along.x);
            var first = Point(center, color);
            for (var i = 0; i < DiscSides; i++)
            {
                var way = Way(i * FullTurn / DiscSides);
                Point(center + along * (way.x * radii.x) + across * (way.y * radii.y), color);
                _batch.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % DiscSides);
            }
        }

        /// <summary>A shape every corner of which is seen from the center.</summary>
        public void Fan(Vector2 center, Vector2[] corners, int count, Color color)
        {
            var first = Point(center, color);
            for (var i = 0; i < count; i++)
            {
                Point(corners[i], color);
                _batch.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % count);
            }
        }

        public void Loop(Vector2[] corners, int count, float width, Color color)
        {
            for (var i = 0; i < count; i++)
            {
                Line(corners[i], corners[(i + 1) % count], width, color);
            }
        }

        /// <summary>Part of an ellipse.</summary>
        public void Arc(Vector2 center, Vector2 radii, float turn, float from, float sweep, float width, Color color)
        {
            var along = Way(turn);
            var across = new Vector2(-along.y, along.x);
            var steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep) / 0.26f));
            var last = center + along * (Mathf.Cos(from) * radii.x) + across * (Mathf.Sin(from) * radii.y);
            for (var i = 1; i <= steps; i++)
            {
                var way = Way(from + sweep * i / steps);
                var next = center + along * (way.x * radii.x) + across * (way.y * radii.y);
                Line(last, next, width, color);
                last = next;
            }
        }

        /// <summary>A soft light around a stretch; both ends the same = around a point.</summary>
        public void Halo(Vector2 from, Vector2 to, float radius, Color color, float strength)
        {
            if (radius <= 0f || strength <= 0f)
            {
                return;
            }

            var core = Fade(color, HaloAlpha * strength);
            var middle = Fade(color, HaloMiddleAlpha * strength);
            var edge = Fade(color, 0f);
            var isPoint = (to - from).sqrMagnitude < 0.0001f;
            var turn = isPoint ? 0f : Mathf.Atan2(to.y - from.y, to.x - from.x);
            // Half a turn around each end; the joints between the two halves make the straight part.
            var first = _batch.Vertices.Count;
            for (var i = 0; i < DiscSides; i++)
            {
                var isStart = i < DiscSides / 2;
                var way = Way(turn + Mathf.PI / 2f + (isStart ? i : i - 1) * Mathf.PI / (DiscSides / 2 - 1));
                var end = isStart ? from : to;
                Point(end, core);
                Point(end + way * (radius * HaloMiddle), middle);
                Point(end + way * radius, edge);
            }

            for (var i = 0; i < DiscSides; i++)
            {
                var a = first + i * 3;
                var b = first + (i + 1) % DiscSides * 3;
                Join(a, b);
                Join(a + 1, b + 1);
            }
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            var first = Point(a, color);
            Point(b, color);
            Point(c, color);
            _batch.AddTriangle(first, first + 1, first + 2);
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            var first = Point(a, color);
            Point(b, color);
            Point(c, color);
            Point(d, color);
            _batch.AddTriangle(first, first + 1, first + 2);
            _batch.AddTriangle(first, first + 2, first + 3);
        }

        public static Vector2 Way(float angle)
        {
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static Vector2 Side(Vector2 from, Vector2 to)
        {
            var along = to - from;
            var length = along.magnitude;
            return length < 1e-5f ? Vector2.up : new Vector2(-along.y, along.x) / length;
        }

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private void Drop(Vector2 head, Vector2 tail, float headWidth, float tailWidth, Color color)
        {
            var side = Side(head, tail);
            var ahead = new Vector2(-side.y, side.x) * (headWidth / 2f);
            var right = side * (headWidth / 2f);
            const float Round = 0.7f;
            Taper(head, tail, headWidth, tailWidth, color);
            Quad(head + right, head + (right + ahead) * Round, head + ahead, head - right, color);
            Triangle(head - right, head + ahead, head + (ahead - right) * Round, color);
        }

        private void Join(int a, int b)
        {
            _batch.AddTriangle(a, a + 1, b + 1);
            _batch.AddTriangle(a, b + 1, b);
        }

        private int Point(Vector2 place, Color color)
        {
            color.a *= !HasInk && color == Ink ? 0f : Alpha;
            return _batch.AddPoint(IsoView.Right * place.x + IsoView.Up * place.y + IsoView.Forward * _depth, color);
        }
    }
}
