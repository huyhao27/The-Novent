using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The shapes stretched between two points: shots, ropes, beams, bolts, cuts, the thruster jet.</summary>
    public sealed class VfxPathPainter
    {
        private const float FullTurn = ScreenPen.FullTurn;
        private const int BoltSteps = 7;
        private const int ForkSteps = 6;
        private const int TwigSteps = 3;
        private static readonly Color s_steel = new Color32(201, 208, 224, 255);
        private static readonly Vector2[] s_dart =
        {
            new Vector2(0f, 0f), new Vector2(-0.35f, 0.09f), new Vector2(-0.8f, 0.07f), new Vector2(-1.05f, 0.26f),
            new Vector2(-0.92f, 0f), new Vector2(-1.05f, -0.26f), new Vector2(-0.8f, -0.07f), new Vector2(-0.35f, -0.09f)
        };

        private readonly ScreenPen _pen;
        private readonly Vector2[] _corners = new Vector2[28];

        public VfxPathPainter(ScreenPen pen)
        {
            _pen = pen;
        }

        /// <summary>False when the shape is not drawn between two points.</summary>
        public static bool CanDraw(VfxShape shape)
        {
            return shape >= VfxShape.Bullet && shape <= VfxShape.Lash;
        }

        /// <summary>Share of the way a flying shot has covered; without speed it is there at once.</summary>
        public static float Reached(VfxDef def, float age, float length)
        {
            // Half a frame ahead, so the first frame already shows something.
            const float Lead = 1f / 120f;
            return def.Speed > 0f ? Mathf.Min(1f, def.Speed * (age + Lead) / Mathf.Max(length, 0.01f)) : 1f;
        }

        public void Draw(in VfxPath path, in VfxArgs args)
        {
            switch (path.Def.Shape)
            {
                case VfxShape.Bullet: Bullet(path, args.Age); break;
                case VfxShape.Helix: Helix(path, args, path.To, 1f); break;
                case VfxShape.Lash: Lash(path, args); break;
                case VfxShape.Dart: Dart(path, args.Age); break;
                case VfxShape.Beam: Beam(path); break;
                case VfxShape.Cut: Cut(path, args.Radius, 0f); break;
                case VfxShape.CutArc: Cut(path, args.Radius, 0.16f); break;
                case VfxShape.Hex: Hex(path, args); break;
                case VfxShape.Jet: Jet(path, args); break;
                case VfxShape.Mark: Mark(path, args); break;
                case VfxShape.Fork: Fork(path, args.Branch); break;
                case VfxShape.Arc: Arc(path); break;
                case VfxShape.Pulse: Pulse(path); break;
                case VfxShape.Item: Item(path); break;
                case VfxShape.Orb: Orb(path, args); break;
            }
        }

        private static float Jitter(float number)
        {
            return VfxBitPainter.Noise(number) - 0.5f;
        }

        // A bright body, a straight trail behind it, falling apart near the end.
        private void Bullet(in VfxPath path, float age)
        {
            var way = path.To - path.From;
            var length = Mathf.Max(0.01f, way.magnitude);
            var size = path.Def.Size;
            var head = Reached(path.Def, age, length);
            var body = Mathf.Min(1f, 3.6f / length) * (path.Def.Speed > 0f ? 1f : Mathf.Max(0f, 1f - age / 0.06f));
            var broken = Mathf.Max(0f, (path.Progress - 0.6f) / 0.4f);
            var pieces = broken > 0f ? Mathf.Clamp(Mathf.RoundToInt(length * head / 0.9f), 1, 24) : 1;
            var width = size * 1.7f * (1f - 0.4f * path.Progress);
            for (var i = 0; i < pieces && broken < 1f; i++)
            {
                var from = (i + broken * 0.5f) / pieces;
                var to = (i + 1f - broken * 0.5f) / pieces;
                _pen.Stroke(path.From + way * (to * head), path.From + way * (from * head),
                    width * (0.35f + 0.65f * to), width * 0.3f * to, path.Color, path.Progress < 0.4f, InkOf(width));
            }

            if (body > 0f && (path.Def.Speed <= 0f || head < 1f))
            {
                _pen.Stroke(path.From + way * head, path.From + way * Mathf.Max(0f, head - body), size * 3f, size * 1.2f, path.Color, true, InkOf(size * 3f));
            }
        }

        private static float InkOf(float width)
        {
            return Mathf.Min(0.042f, 0.014f + width * 0.45f);
        }

        private void Lash(in VfxPath path, in VfxArgs args)
        {
            var whole = args;
            whole.Slack = 0f;
            Helix(path, whole, path.To, Mathf.Sin(path.Progress * Mathf.PI));
        }

        // Two twisted strands; beads run back to the source. Tight = straighter and trembling, slack = gaps.
        private void Helix(in VfxPath path, in VfxArgs args, Vector2 to, float reach)
        {
            var def = path.Def;
            Strands(path, to, reach, Mathf.Lerp(def.Size, def.SizeEnd, args.Tension) + args.Slack * 0.5f * def.Size, args.Tension, args.Slack);
            var way = (to - path.From) * reach;
            var length = Mathf.Max(0.01f, way.magnitude);
            for (var i = 0; i < def.Count; i++)
            {
                var place = 1f - Mathf.Repeat(path.Time * def.Speed / length + i / (float)def.Count, 1f);
                if (!IsGap(place * length, path.Time, args.Slack))
                {
                    _pen.Dot(path.From + way * place, 0.09f, 0.03f, path.Color, 0.055f);
                }
            }
        }

        private static bool IsGap(float along, float time, float slack)
        {
            return slack > 0f && Mathf.Repeat(along * 1.6f + time * 1.5f, 1f) < slack * 0.7f;
        }

        private void Strands(in VfxPath path, Vector2 to, float reach, float swing, float tension, float slack)
        {
            const float Twist = 5.5f;
            const float Width = 0.075f;
            var way = (to - path.From) * reach;
            var length = way.magnitude;
            if (length < 0.05f)
            {
                return;
            }

            var side = new Vector2(-way.y, way.x) / length;
            var steps = Mathf.Clamp(Mathf.RoundToInt(length / 0.16f), 12, 60);
            var phase = path.Time * 9f;
            var tremble = path.IsCalm ? 0f : tension * 0.02f;
            // The half of a strand lying behind goes first and darker.
            for (var pass = 0; pass < 4; pass++)
            {
                var isFront = pass >= 2;
                var isInk = pass % 2 == 0;
                var color = isInk ? ScreenPen.Ink : isFront ? path.Color : path.EndColor;
                for (var strand = 0; strand < 2; strand++)
                {
                    var offset = strand * Mathf.PI - phase;
                    var last = path.From;
                    for (var i = 1; i <= steps; i++)
                    {
                        var share = i / (float)steps;
                        var ends = Mathf.Min(1f, Mathf.Sin(share * Mathf.PI) * 3f);
                        var sway = (Mathf.Sin(share * length * Twist + offset) * swing
                            + Mathf.Sin(share * 31f + path.Time * 140f) * tremble) * ends;
                        var next = path.From + way * share + side * sway;
                        if (Mathf.Cos(share * length * Twist + offset) > 0f == isFront && !IsGap(share * length, path.Time, slack))
                        {
                            _pen.Line(last, next, isInk ? Width * 1.8f : Width, color);
                        }

                        last = next;
                    }
                }
            }
        }

        private void Dart(in VfxPath path, float age)
        {
            var way = path.To - path.From;
            var length = Mathf.Max(0.01f, way.magnitude);
            var head = Reached(path.Def, age, length);
            var tail = Mathf.Min(head, Mathf.Max(0f, path.Progress * 1.3f - 0.3f));
            if (tail < head)
            {
                _pen.Stroke(path.From + way * head, path.From + way * tail, path.Def.Size * 1.6f * (1f - path.Progress * 0.5f), 0f, path.Color, false, 0.0185f);
            }

            if (path.Def.Speed > 0f ? head >= 1f : age > 0.05f)
            {
                return;
            }

            const float Scale = 0.42f;
            var along = way / length;
            for (var i = 0; i < s_dart.Length; i++)
            {
                var corner = s_dart[i] * Scale;
                _corners[i] = path.From + way * head + new Vector2(
                    along.x * corner.x - along.y * corner.y, along.y * corner.x + along.x * corner.y);
            }

            var middle = path.From + way * head - along * (0.6f * Scale);
            _pen.Loop(_corners, s_dart.Length, 0.05f, ScreenPen.Ink);
            _pen.Fan(middle, _corners, s_dart.Length, path.Color);
        }

        private void Beam(in VfxPath path)
        {
            var way = path.To - path.From;
            var length = Mathf.Max(0.01f, way.magnitude);
            _pen.Wire(path.From, path.To, path.Def.Size, path.Color, false);
            for (var i = 0; i < path.Def.Count; i++)
            {
                var start = Mathf.Repeat(path.Time * path.Def.Speed / length + i / (float)path.Def.Count, 1f);
                var end = Mathf.Min(1f, start + 0.12f / length);
                _pen.Wire(path.From + way * start, path.From + way * end, path.Def.Size * 1.6f, path.Color, true);
            }
        }

        // Runs from the edge of the thing to the blade at the goal, cooling towards the edge.
        private void Cut(in VfxPath path, float length, float bend)
        {
            var way = (path.To - path.From).normalized;
            var side = new Vector2(-way.y, way.x);
            for (var pass = 0; pass < 2; pass++)
            {
                var last = path.To - way * length;
                for (var i = 0; i < VfxDef.RampSteps; i++)
                {
                    var share = (i + 1f) / VfxDef.RampSteps;
                    var next = path.To + way * ((share - 1f) * length) + side * (bend * Mathf.Sin(share * Mathf.PI) * Mathf.Min(1f, length));
                    var width = path.Def.Size * (0.35f + 0.65f * i / VfxDef.RampSteps);
                    _pen.Line(last, next, pass == 0 ? width + 0.028f : width, pass == 0 ? ScreenPen.Ink : path.Def.Ramp[VfxDef.RampSteps - 1 - i]);
                    last = next;
                }
            }
        }

        // Closes around the body, then loses one side after the other.
        private void Hex(in VfxPath path, in VfxArgs args)
        {
            const float CloseSeconds = 0.15f;
            var radius = (args.Radius + path.Def.Size) * (path.IsCalm ? 1f : 1f + 0.15f * Mathf.Max(0f, 1f - args.Age / CloseSeconds));
            var turn = path.IsCalm ? 0f : args.Age * 0.4f;
            var sides = Mathf.Clamp01(args.Share) * 6f;
            for (var i = 0; i < sides; i++)
            {
                var from = path.To + ScreenPen.Way(turn + i * FullTurn / 6f) * radius;
                var to = path.To + ScreenPen.Way(turn + (i + 1) * FullTurn / 6f) * radius;
                to = Vector2.Lerp(from, to, Mathf.Min(1f, sides - i) * 0.88f);
                _pen.Line(from, to, 0.14f, ScreenPen.Ink);
                _pen.Line(from, to, 0.09f, path.Color);
                _pen.Line(from, to, 0.03f, Color.white);
                _pen.Dot(from, 0.062f, 0.023f, path.Color, 0.036f);
            }
        }

        // Puffs piled into one body: narrow and bright at the nozzle, wide, pale and scattered at the end.
        private void Jet(in VfxPath path, in VfxArgs args)
        {
            var def = path.Def;
            var way = path.To - path.From;
            var lag = ScreenPen.ToScreen(args.Lag.ToWorld());
            var length = args.Stretch * def.Speed * def.Life;
            var force = Mathf.Clamp01(args.Stretch - 1f);
            var scale = (0.8f + 0.2f * args.Stretch) * (0.6f + 0.4f * force);
            var side = new Vector2(-way.y, way.x).normalized;
            var alpha = _pen.Alpha * args.Strength;
            for (var pass = 0; pass < 4; pass++)
            {
                var color = def.Ramp[pass == 0 ? 6 : pass == 1 ? 2 : pass == 2 ? 1 : 0];
                var reach = pass < 2 ? 1f : pass == 2 ? 0.8f : 0.55f;
                var size = pass < 2 ? 1f : pass == 2 ? 0.62f : 0.5f;
                for (var i = 0; i < def.Count; i++)
                {
                    var turn = i / (float)def.Count + args.Turns;
                    var number = i * 7.3f + Mathf.Floor(turn) * 3.1f;
                    var place = Mathf.Clamp01(Mathf.Repeat(turn, 1f) + Jitter(number) * 1.4f / def.Count);
                    if (place > reach)
                    {
                        continue;
                    }

                    var radius = Mathf.Lerp(def.Size, def.SizeEnd, place) * scale * (0.9f + 0.8f * Jitter(number + 1.7f));
                    var center = path.From + Vector2.Lerp(way, lag, place) * (place * length)
                        + side * (Jitter(number + 4.9f) * radius * 1.9f * place);
                    _pen.Alpha = alpha * Mathf.Min(1f, (1f - place) / 0.4f) * (0.3f + 0.7f * force);
                    _pen.Disc(center, radius * size * (pass < 2 ? 1f : 1f - place / reach * 0.6f) + (pass == 0 ? 0.02f : 0f), color);
                }
            }

            _pen.Alpha = alpha;
            for (var nozzle = -1; nozzle <= 1; nozzle += 2)
            {
                var from = path.From + side * (nozzle * 0.042f * scale);
                Flame(from, way * length, side, 0.05f * scale, 0.42f, def.Ramp[6]);
                Flame(from, way * length, side, 0.036f * scale, 0.39f, def.Ramp[2]);
                Flame(from, way * length, side, 0.022f * scale, 0.34f, def.Ramp[0]);
            }
        }

        private void Flame(Vector2 from, Vector2 way, Vector2 side, float width, float reach, Color color)
        {
            var belly = from + way * (reach * 0.4f);
            _pen.Taper(from, belly, width * 1.4f, width * 2f, color);
            _pen.Taper(belly, from + way * reach, width * 2f, 0f, color);
        }

        private void Mark(in VfxPath path, in VfxArgs args)
        {
            const float Ink = 0.04f;
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < args.PointCount - 1; i++)
                {
                    var from = args.IsTapered ? i / (args.PointCount - 1f) : 1f;
                    var to = args.IsTapered ? (i + 1f) / (args.PointCount - 1f) : 1f;
                    var ink = pass == 0 ? Ink : 0f;
                    _pen.Taper(
                        ScreenPen.ToScreen(args.Points[i].ToWorld()), ScreenPen.ToScreen(args.Points[i + 1].ToWorld()),
                        path.Def.Size * from + ink, path.Def.Size * to + ink, pass == 0 ? ScreenPen.Ink : path.Color);
                }
            }
        }

        // Eight shapes a second.
        private void Bolt(in VfxPath path)
        {
            var way = path.To - path.From;
            var side = new Vector2(-way.y, way.x).normalized;
            var beat = path.IsCalm ? 0 : Mathf.FloorToInt(path.Time * 8f);
            for (var i = 0; i < path.Def.Count; i++)
            {
                for (var pass = 0; pass < 3; pass++)
                {
                    var width = (pass == 0 ? 0.17f : pass == 1 ? 0.11f : 0.045f) * (i > 0 ? 0.6f : 1f);
                    var last = path.From;
                    for (var step = 1; step <= BoltSteps; step++)
                    {
                        var bend = step < BoltSteps ? Jitter(beat * 13 + i * 5 + step) * 2f * path.Def.Size : 0f;
                        var next = path.From + way * (step / (float)BoltSteps) + side * bend;
                        _pen.Line(last, next, width, PassColor(pass, path.Color));
                        last = next;
                    }
                }
            }
        }

        private static Color PassColor(int pass, Color color)
        {
            return pass == 0 ? ScreenPen.Ink : pass == 1 ? color : Color.white;
        }

        // A bolt between two clamps.
        private void Arc(in VfxPath path)
        {
            Bolt(path);
            var along = (path.To - path.From).normalized;
            Clamp(path.From, -along);
            Clamp(path.To, along);
        }

        private void Clamp(Vector2 place, Vector2 outwards)
        {
            var side = new Vector2(-outwards.y, outwards.x);
            var neck = place + outwards * 0.13f;
            for (var pass = 0; pass < 2; pass++)
            {
                var width = pass == 0 ? 0.17f : 0.11f;
                var color = pass == 0 ? ScreenPen.Ink : s_steel;
                _pen.Line(place + outwards * 0.3f, neck, width, color);
                _pen.Line(neck, place + side * 0.12f, width, color);
                _pen.Line(neck, place - side * 0.12f, width, color);
            }
        }

        // Thick at the root, one twig, a new shape every 60 ms.
        private void Fork(in VfxPath path, int branch)
        {
            const float BeatSeconds = 0.06f;
            var number = (path.IsCalm ? 0 : Mathf.FloorToInt(path.Time / BeatSeconds)) * 13 + branch * 37;
            var way = path.To - path.From;
            var turn = Jitter(number + 5) > 0f ? 0.6f : -0.6f;
            var twig = new Vector2(
                way.x * Mathf.Cos(turn) - way.y * Mathf.Sin(turn), way.x * Mathf.Sin(turn) + way.y * Mathf.Cos(turn)) * 0.3f;
            for (var pass = 0; pass < 3; pass++)
            {
                Crooked(path.From, way, ForkSteps, path.Def.Size, number, pass, path.Color);
                Crooked(CrookedPoint(path.From, way, 3, ForkSteps, number), twig, TwigSteps, path.Def.Size * 0.5f, number + 9, pass, path.Color);
            }
        }

        private static Vector2 CrookedPoint(Vector2 from, Vector2 way, int step, int steps, float number)
        {
            var bend = step > 0 && step < steps ? Jitter(number + step * 1.9f) * 0.24f : 0f;
            return from + way * (step / (float)steps) + new Vector2(-way.y, way.x) * bend;
        }

        private void Crooked(Vector2 from, Vector2 way, int steps, float width, float number, int pass, Color color)
        {
            var last = from;
            for (var step = 1; step <= steps; step++)
            {
                var next = CrookedPoint(from, way, step, steps, number);
                var thick = width * (1f - (step - 0.5f) / steps) + width * 0.12f;
                _pen.Line(last, next, pass == 0 ? thick + 0.035f : pass == 1 ? thick : thick * 0.45f, PassColor(pass, color));
                last = next;
            }
        }

        private void Pulse(in VfxPath path)
        {
            var tail = Mathf.Max(0f, path.Progress * 1.25f - 0.25f);
            var head = Mathf.Min(1f, path.Progress * 1.25f);
            _pen.Wire(path.From, Vector2.Lerp(path.From, path.To, head), path.Def.Size * 0.5f, path.EndColor, false);
            _pen.Wire(Vector2.Lerp(path.From, path.To, tail), Vector2.Lerp(path.From, path.To, head), path.Def.Size * 1.6f, path.Color, true);
        }

        // Rises in a bow and falls into the bag.
        private void Item(in VfxPath path)
        {
            var share = path.Progress * path.Progress;
            var place = Bow(path, share);
            _pen.Stroke(place, Bow(path, Mathf.Max(0f, share - 0.22f)), 0.12f, 0f, path.Color, false, 0.03f);
            var radius = Mathf.Lerp(path.Def.Size, path.Def.SizeEnd, share) * 0.3f;
            _pen.Dot(place, radius, 0.02f, path.Color, radius * 0.5f);
        }

        private static Vector2 Bow(in VfxPath path, float share)
        {
            return Vector2.Lerp(path.From, path.To, share) + Vector2.up * (Mathf.Sin(share * Mathf.PI) * 0.45f);
        }

        // The catch shrinks to a ball of light and is pulled along the line into the muzzle.
        private void Orb(in VfxPath path, in VfxArgs args)
        {
            const int Corners = 28;
            var pull = Mathf.Max(0f, (path.Progress - 0.25f) / 0.75f);
            pull *= pull;
            var place = Vector2.Lerp(path.To, path.From, pull);
            if (path.Def.Count > 0)
            {
                Strands(path, place, 1f, path.Def.SizeEnd * 0.5f, args.Tension, 0f);
            }

            var radius = Mathf.Lerp(path.Def.Size, path.Def.SizeEnd, Mathf.Min(1f, path.Progress / 0.25f));
            var along = (path.From - path.To).normalized;
            var stretch = new Vector2(1f + 1.4f * Mathf.Sqrt(pull) * (1f - pull), 1f - 0.3f * pull);
            for (var pass = 0; pass < 3; pass++)
            {
                var size = pass == 0 ? radius + 0.045f : pass == 1 ? radius : radius * 0.5f;
                for (var i = 0; i < Corners; i++)
                {
                    var angle = i * FullTurn / Corners;
                    var ripple = path.IsCalm ? 1f : 1f + 0.06f * Mathf.Sin(angle * 3f + path.Time * 45f) + 0.04f * Mathf.Sin(angle * 2f - path.Time * 30f);
                    var corner = Vector2.Scale(ScreenPen.Way(angle), stretch) * (size * ripple);
                    _corners[i] = place + new Vector2(along.x * corner.x - along.y * corner.y, along.y * corner.x + along.x * corner.y);
                }

                _pen.Fan(place, _corners, Corners, PassColor(pass, path.Color));
            }
        }
    }
}
