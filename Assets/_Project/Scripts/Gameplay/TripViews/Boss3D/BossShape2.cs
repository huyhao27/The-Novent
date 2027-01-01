using System;
using static Novent.Gameplay.TripViews.BossShape;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Measures and maths of phase 2 Scrapmaw, a port of web 164 trum-3d/so.mjs (SO2, dungDang2) and the static
    /// half of dong-tac-2.mjs (thanTheo, tayTheo). Axes of a pose: x towards claw C1, y up, z backwards, u.
    /// </summary>
    public static class BossShape2
    {
        /// <summary>Points of the body line, tail tip to neck.</summary>
        public const int Marks = 9;

        /// <summary>Claws C1, C2, C3.</summary>
        public const int Claws = 3;

        /// <summary>Points of a claw arm: shoulder, elbow, forearm, ringed wrist, claw tip.</summary>
        public const int Joints = 5;

        private const int CurveSteps = 8;

        /// <summary>A base pose: body points with radius, mouth centre, mouth tilt rad, claw arms.</summary>
        public sealed class Stance
        {
            public P4[] Body;
            public P4 Head;
            public double Tilt;
            public P4[][] Arms;
        }

        /// <summary>0 crouched, 1 chest open (GOC2).</summary>
        public static readonly Stance[] Base =
        {
            Make(
                new[]
                {
                    new P4(-1.0, 3.7, 1.95, 0.05), new P4(-1.1, 3.15, 2.2, 0.22), new P4(-0.85, 2.45, 2.2, 0.44),
                    new P4(-0.4, 1.88, 1.6, 0.67), new P4(-0.05, 1.62, 0.7, 0.9), new P4(0, 1.7, -0.2, 1.08),
                    new P4(0, 2.2, -0.78, 1.04), new P4(0, 2.8, -1.1, 0.95), new P4(0, 3.1, -1.4, 0.9)
                },
                new P4(0, 3.1, -1.4), Math.Atan(0.85),
                new[]
                {
                    new[] { new P4(0.55, 1.95, -0.4, 0.34), new P4(1.35, 2.3, -0.5, 0.3), new P4(1.95, 1.95, -0.75, 0.27), new P4(2.12, 1.45, -0.95, 0.25), new P4(2.0, 0.75, -2.05, 0.02) },
                    new[] { new P4(-0.5, 1.6, -0.6, 0.34), new P4(-1.0, 1.65, -1.05, 0.3), new P4(-1.32, 1.25, -1.4, 0.27), new P4(-1.4, 0.85, -1.55, 0.25), new P4(-1.25, 0.1, -2.6, 0.02) },
                    new[] { new P4(-0.55, 1.7, 0.25, 0.34), new P4(-1.4, 1.95, 0.2, 0.3), new P4(-1.98, 1.5, 0.02, 0.27), new P4(-2.12, 1.05, -0.12, 0.25), new P4(-2.3, 0.3, -1.15, 0.02) }
                }),
            Make(
                new[]
                {
                    new P4(-1.9, 2.3, 2.2, 0.05), new P4(-1.75, 1.7, 2.45, 0.22), new P4(-1.3, 1.15, 2.4, 0.44),
                    new P4(-0.6, 0.88, 1.75, 0.67), new P4(-0.05, 1.0, 0.85, 0.9), new P4(0, 1.55, 0.15, 1.08),
                    new P4(0, 2.35, 0.28, 1.04), new P4(0, 3.1, 0.55, 0.95), new P4(0, 3.6, 0.45, 0.9)
                },
                new P4(0, 3.6, 0.45), Math.Atan(1 / 0.62),
                new[]
                {
                    new[] { new P4(0.6, 2.0, 0.1, 0.34), new P4(1.4, 2.5, 0.2, 0.3), new P4(2.05, 2.45, -0.1, 0.27), new P4(2.35, 2.1, -0.35, 0.25), new P4(2.55, 1.3, -1.45, 0.02) },
                    new[] { new P4(-0.55, 1.35, -0.2, 0.34), new P4(-1.15, 1.35, -0.7, 0.3), new P4(-1.55, 0.95, -0.95, 0.27), new P4(-1.62, 0.55, -1.1, 0.25), new P4(-1.5, -0.1, -2.15, 0.02) },
                    new[] { new P4(-0.6, 1.9, 0.3, 0.34), new P4(-1.5, 2.3, 0.35, 0.3), new P4(-2.15, 2.0, 0.2, 0.27), new P4(-2.35, 1.6, 0.05, 0.25), new P4(-2.55, 0.8, -1.0, 0.02) }
                })
        };

        /// <summary>One claw arm as the crouch holds it (GOC_TAY): what solving it keeps.</summary>
        public sealed class Rest
        {
            public double Claw, Straight, Length;
            public P4 Aim;
            public readonly P4[] Bend = new P4[2];
            public readonly double[] R = new double[Joints];
        }

        public static readonly Rest[] Arms = RestArms();

        /// <summary>Longest reach of each arm, claw included (DAI_TAY).</summary>
        public static double Reach(int claw) => Arms[claw].Length + Arms[claw].Claw;

        public static double Len3(P4 v) => Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);

        public static P4 Unit(P4 v)
        {
            var l = Len3(v);
            l = l == 0 ? 1 : l;
            return new P4(v.X / l, v.Y / l, v.Z / l);
        }

        private static P4 Cross(P4 a, P4 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        private static double Dot(P4 a, P4 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        private static P4 Xyz(P4 v) => new(v.X, v.Y, v.Z);

        // A positive angle swings the nose (-z) towards C1 (+x).
        private static P4 AroundY(P4 v, double a) =>
            new(v.X * Math.Cos(a) - v.Z * Math.Sin(a), v.Y, v.Z * Math.Cos(a) + v.X * Math.Sin(a));

        /// <summary>The body numbers thanTheo takes (YEN2 names).</summary>
        public struct Torso
        {
            public double Co, S, Ngua, Dau, Rut, Ha, Toi, Van, Lan, Ngang, Nang, Thang, Phong;
        }

        /// <summary>The posed body points, mouth and shoulders, and the side of the C1 hip (roll turns it).</summary>
        public sealed class Posed
        {
            public readonly P4[] Body = new P4[Marks];
            public readonly P4[] Shoulder = new P4[Claws];
            public P4 Head, Side;
            public double Tilt;
        }

        private static readonly double[] s_curl = { 0, 0, 0, 0.25, 0.45, 0.3, -0.1, -0.35, -0.25 };
        private static readonly double[] s_tilt = { 0, 0.3, 0.65, 1, 1 };
        private static readonly double[] s_stretch = { 0, 0, 0.3, 0.75, 1 };
        private static readonly double[] s_lift = { 1, 0.9, 0.7, 0.4 };
        private static readonly double[] s_swing = { 1.55, 1.25, 0.8, 0.4 };

        /// <summary>thanTheo: the numbers P on the base pose mo, with the delayed sideways angle of four tail joints.</summary>
        public static void Pose(in Torso p, double mo, double[] tail, Posed into)
        {
            var a = Base[0];
            var b = Base[1];
            var pivot = Tron(a.Body[4], b.Body[4], mo);
            var m = into.Body;
            for (var i = 4; i < Marks; i++)
            {
                var q = Tron(a.Body[i], b.Body[i], mo);
                var bent = Bend(p, pivot, q, s_tilt[i - 4], s_stretch[i - 4]);
                bent.X += p.S * s_curl[i];
                bent.W = q.W * Math.Pow(p.Co, -0.45);
                m[i] = bent;
            }
            var head = Bend(p, pivot, Tron(a.Head, b.Head, mo), 1, 1);
            head.X += p.S * s_curl[8];
            // Tail: joint by joint from the hip, the offset building up towards the tip.
            for (var i = 3; i >= 0; i--)
            {
                var from = Tron(a.Body[i], b.Body[i], mo);
                var v = Xyz(from - Tron(a.Body[i + 1], b.Body[i + 1], mo));
                var l = Len3(v);
                var h = Unit(Tron(Unit(v), Unit(new P4(0, i > 1 ? -0.2 : 0.02, 1)), p.Thang));
                var n = p.Nang * Rad * s_lift[i];
                var flat = Math.Sqrt(h.X * h.X + h.Z * h.Z);
                var over = flat == 0 ? 1 : flat;
                h = new P4(h.X * Math.Cos(n) - (h.X / over) * h.Y * Math.Sin(n), h.Y * Math.Cos(n) + flat * Math.Sin(n),
                    h.Z * Math.Cos(n) - (h.Z / over) * h.Y * Math.Sin(n));
                h = AroundY(h, -tail[i] * Rad * s_swing[i]);
                var at = Xyz(m[i + 1]) + h * (l * (1 + 0.12 * p.Thang));
                at.W = from.W;
                m[i] = at;
            }
            var cl = Math.Cos(p.Lan * Rad);
            var sl = Math.Sin(p.Lan * Rad);
            for (var i = 0; i < Marks; i++)
            {
                var q = Whole(p, cl, sl, m[i]);
                q.Y = Math.Max(q.Y, m[i].W * p.Phong * 0.94);
                q.W = m[i].W;
                m[i] = q;
            }
            var d = Whole(p, cl, sl, head);
            d.Y = Math.Max(d.Y, 1.0);
            into.Head = d;
            for (var t = 0; t < Claws; t++)
            {
                into.Shoulder[t] = Whole(p, cl, sl, Bend(p, pivot, Xyz(Tron(a.Arms[t][0], b.Arms[t][0], mo)), 0.3, 0));
            }
            into.Side = new P4(cl, -sl, 0);
            into.Tilt = a.Tilt + (b.Tilt - a.Tilt) * mo + (p.Ngua + p.Dau) * Rad;
        }

        // w: how much of the rear and twist this point takes, ahead: how much of the head reach.
        private static P4 Bend(in Torso p, P4 pivot, P4 at, double w, double ahead)
        {
            var z = pivot.Z + (at.Z - pivot.Z) * p.Co;
            var a = p.Ngua * Rad * w;
            var dy = at.Y - pivot.Y;
            var dz = z - pivot.Z;
            var y = pivot.Y + dy * Math.Cos(a) - dz * Math.Sin(a);
            z = pivot.Z + dz * Math.Cos(a) + dy * Math.Sin(a) - p.Rut * ahead;
            var v = AroundY(new P4(at.X - pivot.X, 0, z - pivot.Z), p.Van * Rad * w);
            return new P4(pivot.X + v.X, y, pivot.Z + v.Z);
        }

        // The whole animal: roll, sink, shift, never into the floor.
        private static P4 Whole(in Torso p, double cl, double sl, P4 q)
        {
            const double axis = 1.1;
            var dy = q.Y - axis;
            return new P4(q.X * cl + dy * sl, axis + dy * cl - q.X * sl - p.Ha, q.Z - p.Toi);
        }

        /// <summary>tayTheo: arm from shoulder to claw tip, the claw pointing along aim. The elbow bends with the slack.</summary>
        public static void Arm(int claw, P4 shoulder, P4 tip, P4 aim, P4[] into)
        {
            var o = Arms[claw];
            var s = Xyz(shoulder);
            var wrist = Xyz(tip) - aim * o.Claw;
            var day = Xyz(wrist - s);
            var c = Len3(day);
            var x = Unit(day);
            var y = Unit(new P4(0, 1, 0) + x * -x.Y);
            var z = Cross(x, y);
            var bend = Kep(Math.Sqrt(Math.Max(0.01, o.Length * o.Length - c * c) / Math.Max(0.05, o.Length * o.Length - o.Straight * o.Straight)), 0.12, 1.7);
            var thin = c > o.Length ? Math.Sqrt(o.Length / c) : 1; // stretched past its length it narrows
            into[0] = new P4(s.X, s.Y, s.Z, o.R[0]);
            for (var i = 0; i < 2; i++)
            {
                var k = o.Bend[i];
                var at = s + day * k.X + y * (k.Y * bend) + z * (k.Z * bend);
                at.W = o.R[i + 1] * thin;
                into[i + 1] = at;
            }
            into[3] = new P4(wrist.X, wrist.Y, wrist.Z, o.R[3] * Math.Max(0.8, thin));
            into[4] = new P4(tip.X, tip.Y, tip.Z, o.R[4]);
        }

        /// <summary>The rings of one phase 2 frame (dungDang2), turned into world axes around the simulated centre.</summary>
        public sealed class Shape
        {
            public readonly P4[] Body = new P4[BodyPlaces.Length];

            /// <summary>Way of the back ridge at each ring.</summary>
            public readonly P4[] Back = new P4[BodyPlaces.Length];

            public readonly P4[][] Arms = { new P4[Joints], new P4[Joints], new P4[Joints] };
            public P4 Head;
            public double Length, Puff, Tilt;

            private readonly P4[] _curve = new P4[(Marks - 1) * CurveSteps + 1];
            private readonly double[] _along = new double[(Marks - 1) * CurveSteps + 1];
            private readonly P4[] _tangent = new P4[BodyPlaces.Length];

            /// <summary>g: turn about the vertical, heading plus 90 degrees. dx, dz: move of the whole animal.</summary>
            public void Build(Posed posed, P4[][] arms, double g, double dx, double dz, double puff, double? tho, double breathDepth)
            {
                var c = Math.Cos(g);
                var s = Math.Sin(g);
                P4 Turn(P4 q) => new(q.X * c - q.Z * s + dx, q.Y, q.X * s + q.Z * c + dz, q.W);
                var n = _curve.Length - 1;
                for (var i = 0; i <= n; i++)
                {
                    _curve[i] = Cong(posed.Body, i / (double)n);
                    if (i > 0)
                    {
                        _along[i] = _along[i - 1] + Len3(_curve[i] - _curve[i - 1]);
                    }
                }
                var rings = Body.Length;
                var j = 0;
                for (var i = 0; i < rings; i++)
                {
                    var v = BodyPlaces[i];
                    var q = v * _along[n];
                    while (j < n - 1 && _along[j + 1] < q)
                    {
                        j++;
                    }
                    var p = Tron(_curve[j], _curve[j + 1], (q - _along[j]) / Math.Max(1e-6, _along[j + 1] - _along[j]));
                    _tangent[i] = Unit(_curve[Math.Min(n, j + 2)] - _curve[Math.Max(0, j - 1)]);
                    p.W = Math.Max(0.01, p.W) * puff * (tho.HasValue ? 1 + breathDepth * NhipTho(tho.Value - 0.3 * (1 - v)) : 1);
                    Body[i] = Turn(p);
                }
                var middle = (int)Math.Floor(rings * 0.6 + 0.5);
                var side = posed.Side;
                Back[middle] = Across(Cross(side, _tangent[middle]), _tangent[middle]);
                for (var i = middle + 1; i < rings; i++)
                {
                    Back[i] = Across(Back[i - 1], _tangent[i]);
                }
                for (var i = middle - 1; i >= 0; i--)
                {
                    Back[i] = Across(Back[i + 1], _tangent[i]);
                }
                for (var i = 0; i < rings; i++)
                {
                    var l = Back[i];
                    Back[i] = new P4(l.X * c - l.Z * s, l.Y, l.X * s + l.Z * c);
                }
                for (var t = 0; t < Claws; t++)
                {
                    for (var k = 0; k < Joints; k++)
                    {
                        Arms[t][k] = Turn(arms[t][k]);
                    }
                }
                Head = Turn(posed.Head);
                Length = _along[n];
                Puff = puff;
                Tilt = posed.Tilt;
            }

            private static P4 Across(P4 l, P4 t) => Unit(l - t * Dot(l, t));
        }

        private static Stance Make(P4[] body, P4 head, double tilt, P4[][] arms)
        {
            for (var i = 0; i < body.Length; i++)
            {
                body[i] *= NO;
            }
            foreach (var arm in arms)
            {
                for (var i = 0; i < arm.Length; i++)
                {
                    arm[i] *= NO;
                }
            }
            return new Stance { Body = body, Head = head * NO, Tilt = tilt, Arms = arms };
        }

        private static Rest[] RestArms()
        {
            var list = new Rest[Claws];
            for (var t = 0; t < Claws; t++)
            {
                var k = Base[0].Arms[t];
                var claw = Xyz(k[4] - k[3]);
                var day = Xyz(k[3] - k[0]);
                var x = Unit(day);
                var y = Unit(new P4(0, 1, 0) + x * -x.Y);
                var z = Cross(x, y);
                var o = new Rest { Claw = Len3(claw), Aim = Unit(claw), Straight = Len3(day) };
                for (var i = 1; i <= 2; i++)
                {
                    var v = Xyz(k[i] - k[0]);
                    o.Bend[i - 1] = new P4(Dot(v, x) / Len3(day), Dot(v, y), Dot(v, z));
                }
                for (var i = 1; i <= 3; i++)
                {
                    o.Length += Len3(k[i] - k[i - 1]);
                }
                for (var i = 0; i < Joints; i++)
                {
                    o.R[i] = k[i].W;
                }
                list[t] = o;
            }
            return list;
        }
    }
}
