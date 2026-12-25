using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The shapes of loose bits: sparks, shards, puffs, rings.</summary>
    public sealed class VfxBitPainter
    {
        // The white core belongs to the first two frames.
        private const float CoreSeconds = 0.034f;
        private const float FullTurn = ScreenPen.FullTurn;
        private const float ThinInk = 0.014f;
        private const float ThickInk = 0.04f;
        private static readonly Vector2[] s_plate =
        {
            new Vector2(-1f, 0.55f), new Vector2(0f, 0.78f), new Vector2(0.9f, 0.6f), new Vector2(0.62f, 0.28f),
            new Vector2(0.98f, 0.02f), new Vector2(0.6f, -0.2f), new Vector2(0.8f, -0.62f), new Vector2(0f, -0.5f),
            new Vector2(-0.8f, -0.7f)
        };

        // A stump of a tentacle.
        private static readonly Vector2[] s_piece =
        {
            new Vector2(-0.36f, 0.45f), new Vector2(0.07f, 0.5f), new Vector2(0.37f, -0.02f), new Vector2(0.11f, -0.2f),
            new Vector2(-0.11f, -0.5f), new Vector2(-0.3f, -0.05f)
        };

        private readonly ScreenPen _pen;
        private readonly Vector2[] _corners = new Vector2[20];

        public VfxBitPainter(ScreenPen pen)
        {
            _pen = pen;
        }

        /// <summary>False when the shape is not a loose bit.</summary>
        public static bool CanDraw(VfxShape shape)
        {
            return shape >= VfxShape.Spark && shape <= VfxShape.Claw;
        }

        public void Draw(VfxShape shape, in VfxBit bit)
        {
            switch (shape)
            {
                case VfxShape.Spark: Spark(bit); break;
                case VfxShape.Shard: Shard(bit); break;
                case VfxShape.Glint: Glint(bit); break;
                case VfxShape.Crystal: Crystal(bit); break;
                case VfxShape.Puff: Puff(bit); break;
                case VfxShape.Ring: Ring(bit); break;
                case VfxShape.Ghost: Ghost(bit); break;
                case VfxShape.Drop: Drop(bit); break;
                case VfxShape.Rim: Rim(bit); break;
                case VfxShape.Fog: Fog(bit); break;
                case VfxShape.Blast: Blast(bit); break;
                case VfxShape.Wave: Wave(bit); break;
                case VfxShape.Plate: Turned(s_plate, bit, bit.Share > 0.5f ? 1f : 0.68f, 7f, true); break;
                case VfxShape.Piece: Turned(s_piece, bit, 1f, 4f, false); break;
                case VfxShape.Claw: Claw(bit); break;
            }
        }

        private static float InkOf(float size, float share)
        {
            return Mathf.Clamp(size * share, ThinInk, ThickInk);
        }

        // Longest at birth. A newborn has no tail yet, so it never sticks out behind the thing it left.
        private void Spark(in VfxBit bit)
        {
            var length = Mathf.Min(bit.Size * (1.2f - bit.Progress), bit.Travelled + bit.Size * 0.25f);
            var width = Mathf.Max(0.028f, bit.Size * 0.2f * (1f - bit.Progress * 0.5f));
            _pen.Stroke(bit.Place, bit.Place - ScreenPen.Way(bit.Heading) * length, width, 0f, bit.Color, bit.Progress < 0.4f, 0.02f);
        }

        private void Drop(in VfxBit bit)
        {
            var size = bit.Size * (bit.Share < 0.33f ? 0.55f : bit.Share < 0.67f ? 0.78f : 1f);
            var length = Mathf.Min(size * 2.6f, bit.Travelled + size * 0.6f);
            _pen.Stroke(bit.Place, bit.Place - ScreenPen.Way(bit.Heading) * length, size * 1.5f, 0f, bit.Color, false, 0.024f);
        }

        private void Shard(in VfxBit bit)
        {
            const int Corners = 5;
            var turn = bit.Heading + (bit.Share - 0.5f) * 6f * bit.Progress + bit.Share * FullTurn;
            for (var i = 0; i < Corners; i++)
            {
                var radius = bit.Size * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(i * 2.3f + bit.Share * 9f)));
                _corners[i] = bit.Place + ScreenPen.Way(turn + i * FullTurn / Corners) * radius;
            }

            Inked(bit.Place, Corners, bit.Color, InkOf(bit.Size, 0.22f));
        }

        private void Crystal(in VfxBit bit)
        {
            var way = ScreenPen.Way(bit.Share * FullTurn + (bit.Share - 0.5f) * 7f * bit.Progress) * bit.Size;
            var side = new Vector2(-way.y, way.x) * 0.42f;
            _corners[0] = bit.Place + way;
            _corners[1] = bit.Place + side;
            _corners[2] = bit.Place - way;
            _corners[3] = bit.Place - side;
            Inked(bit.Place, 4, bit.Color, InkOf(bit.Size, 0.2f));
            _pen.Triangle(_corners[0], _corners[1], _corners[2], bit.EndColor);
        }

        private void Glint(in VfxBit bit)
        {
            var size = bit.Size * Mathf.Sin(bit.Progress * Mathf.PI);
            Star(bit, size * 1.12f, ScreenPen.Ink);
            Star(bit, size, bit.Color);
            Star(bit, size * 0.55f, Color.white);
        }

        private void Star(in VfxBit bit, float size, Color color)
        {
            const int Corners = 8;
            for (var i = 0; i < Corners; i++)
            {
                var reach = i % 2 == 1 ? 0.16f : i % 4 == 2 ? 0.65f : 1f;
                _corners[i] = bit.Place + ScreenPen.Way(i * FullTurn / Corners + bit.Progress * 0.5f) * (size * reach);
            }

            _pen.Fan(bit.Place, _corners, Corners, color);
        }

        // Rimmed with its own last colour instead of ink: gas, not gravel.
        private void Puff(in VfxBit bit)
        {
            const int Corners = 18;
            _pen.Alpha *= 0.82f;
            for (var i = 0; i < Corners; i++)
            {
                var lobe = 0.82f + 0.18f * Mathf.Abs(Mathf.Cos(i / (float)Corners * Mathf.PI * 3f));
                _corners[i] = bit.Place + ScreenPen.Way(bit.Heading + i * FullTurn / Corners) * (bit.Size * lobe);
            }

            _pen.Fan(bit.Place, _corners, Corners, bit.Color);
            _pen.Loop(_corners, Corners, Mathf.Max(ThinInk, bit.Size * 0.1f), bit.EndColor);
        }

        // Seen edge-on across the way it flies, broken into uneven strokes.
        private void Ring(in VfxBit bit)
        {
            const int Strokes = 5;
            var width = Mathf.Max(0.0185f, 0.05f * (1f - bit.Progress * 0.6f));
            for (var i = 0; i < Strokes; i++)
            {
                var early = Noise(bit.Share * 31f + i);
                var thick = Noise(bit.Share * 47f + i * 3);
                var from = (i / (float)Strokes + bit.Share) * FullTurn + early * 0.35f;
                var sweep = (0.5f + 0.45f * thick) * (1f - bit.Progress * 0.45f);
                var stroke = width * (0.55f + 1.1f * thick) * (1f - bit.Progress * 0.4f);
                var radii = new Vector2(bit.Size * 0.45f, bit.Size);
                _pen.Arc(bit.Place, radii, bit.Heading, from, sweep, stroke + width * 0.9f, ScreenPen.Ink);
                _pen.Arc(bit.Place, radii, bit.Heading, from, sweep, stroke, bit.Color);
                if (bit.Age <= CoreSeconds)
                {
                    _pen.Arc(bit.Place, radii, bit.Heading, from, sweep, stroke * 0.4f, Color.white);
                }
            }
        }

        // Lies on the floor.
        private void Wave(in VfxBit bit)
        {
            const int Strokes = 9;
            var width = Mathf.Max(0.0185f, (0.05f + 0.03f * bit.Size) * (1f - bit.Progress * 0.6f));
            for (var i = 0; i < Strokes; i++)
            {
                var early = Noise(bit.Share * 31f + i);
                var thick = Noise(bit.Share * 47f + i * 3);
                var reach = bit.Size * (1f + (Noise(bit.Share * 11f + i * 5) - 0.5f) * 0.05f);
                var from = ((i + early * 0.45f) / Strokes + bit.Share) * FullTurn;
                var sweep = (0.25f + 0.42f * thick) * (1f - bit.Progress * 0.5f);
                var stroke = width * (0.4f + 1.2f * thick);
                var radii = new Vector2(reach, reach * IsoView.Squash);
                _pen.Arc(bit.Place, radii, 0f, from, sweep, stroke + width * 0.7f, ScreenPen.Ink);
                _pen.Arc(bit.Place, radii, 0f, from, sweep, stroke, bit.Color);
            }
        }

        // The bodies are models, so the afterimage is a plain figure: body and helmet.
        private void Ghost(in VfxBit bit)
        {
            _pen.Alpha = 0.45f * (1f - bit.Progress);
            _pen.Ellipse(bit.Place, new Vector2(0.24f, 0.36f) * bit.Size, 0f, bit.Color);
            _pen.Disc(bit.Place + Vector2.up * (0.42f * bit.Size), 0.21f * bit.Size, bit.Color);
        }

        private void Rim(in VfxBit bit)
        {
            _pen.Alpha = Mathf.Sin(bit.Progress * Mathf.PI);
            var radii = new Vector2(bit.Size * 0.8f, bit.Size);
            _pen.Arc(bit.Place, radii, 0f, 0f, FullTurn, 0.075f, ScreenPen.Ink);
            _pen.Arc(bit.Place, radii, 0f, 0f, FullTurn, 0.045f, bit.Color);
        }

        private void Fog(in VfxBit bit)
        {
            _pen.Alpha = 0.8f * Mathf.Sin(bit.Progress * Mathf.PI);
            _pen.Ellipse(bit.Place, new Vector2(bit.Size, bit.Size * 0.8f), 0f, bit.Color);
        }

        // A long tongue along the shot, two short ones beside it, a breath back.
        private void Blast(in VfxBit bit)
        {
            for (var pass = 0; pass < (bit.Age <= CoreSeconds ? 3 : 2); pass++)
            {
                var size = bit.Size * (pass == 2 ? 0.55f : 1f);
                var color = pass == 0 ? ScreenPen.Ink : pass == 1 ? bit.Color : Color.white;
                var ink = pass == 0 ? 0.028f : 0f;
                Tongue(bit, 0f, 3f, 0.2f, size, ink, color);
                Tongue(bit, 0.6f + bit.Share * 0.2f, 1.35f, 0.14f, size, ink, color);
                Tongue(bit, -0.55f - bit.Share * 0.2f, 1.15f, 0.13f, size, ink, color);
                Tongue(bit, Mathf.PI, 0.8f, 0.12f, size, ink, color);
            }
        }

        private void Tongue(in VfxBit bit, float turn, float length, float width, float size, float ink, Color color)
        {
            var way = ScreenPen.Way(bit.Heading + turn);
            var side = new Vector2(-way.y, way.x) * (size * width + ink);
            var belly = bit.Place + way * (size * length * 0.35f);
            var tip = bit.Place + way * (size * length + ink * 2f);
            _pen.Quad(bit.Place - way * ink, belly + side, tip, belly - side, color);
        }

        private void Claw(in VfxBit bit)
        {
            for (var i = -1; i <= 1; i++)
            {
                var way = ScreenPen.Way(bit.Heading + i * 1.05f) * bit.Size;
                _pen.Stroke(bit.Place + way * 0.35f, bit.Place + way * 1.2f, bit.Size * 0.34f, 0f, bit.Color, bit.Age < CoreSeconds, 0.03f);
            }
        }

        // A cut-out that tumbles as it flies.
        private void Turned(Vector2[] outline, in VfxBit bit, float scale, float spin, bool isSheet)
        {
            var way = ScreenPen.Way(bit.Share * FullTurn + (bit.Share - 0.5f) * spin * bit.Progress);
            var size = bit.Size * scale;
            var flip = isSheet
                ? 0.55f + 0.4f * Mathf.Abs(Mathf.Cos(bit.Share * 9f + bit.Progress * 5f))
                : bit.Share > 0.6f ? -1f : 1f;
            for (var i = 0; i < outline.Length; i++)
            {
                var corner = isSheet ? new Vector2(outline[i].x, outline[i].y * flip) : new Vector2(outline[i].x * flip, outline[i].y);
                _corners[i] = bit.Place + new Vector2(way.x * corner.x - way.y * corner.y, way.y * corner.x + way.x * corner.y) * size;
            }

            Inked(bit.Place, outline.Length, bit.Color, InkOf(size, 0.16f));
            if (isSheet)
            {
                _pen.Disc(bit.Place + new Vector2(way.x * -0.55f - way.y * 0.28f * flip, way.y * -0.55f + way.x * 0.28f * flip) * size,
                    Mathf.Max(0.01f, size * 0.1f), ScreenPen.Ink);
            }
        }

        private void Inked(Vector2 center, int count, Color color, float ink)
        {
            _pen.Fan(center, _corners, count, color);
            _pen.Loop(_corners, count, ink, ScreenPen.Ink);
        }

        /// <summary>A fixed number 0–1 for any number.</summary>
        internal static float Noise(float number)
        {
            return Mathf.Repeat(Mathf.Sin(number * 127.1f) * 43758.5f, 1f);
        }
    }
}
