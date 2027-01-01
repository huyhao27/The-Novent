using System;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A point of a Scrapmaw curve or ring: up to four numbers, as the web's small arrays.</summary>
    public struct P4
    {
        public double X, Y, Z, W;

        public P4(double x, double y, double z = 0, double w = 0)
        {
            X = x; Y = y; Z = z; W = w;
        }

        public static P4 operator +(P4 a, P4 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z, a.W + b.W);
        public static P4 operator -(P4 a, P4 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z, a.W - b.W);
        public static P4 operator *(P4 a, double k) => new(a.X * k, a.Y * k, a.Z * k, a.W * k);
    }

    /// <summary>
    /// Measures and maths of phase 1 Scrapmaw, a line by line port of web 164 trum-3d/so.mjs. Names are kept so
    /// both can be read side by side. Axes: x and z are the game's plane from the pillar, y is height, u.
    /// </summary>
    public static class BossShape
    {
        public const double Rad = Math.PI / 180;
        public const double NO = 1.2;
        public const int BodyRings = 63;
        public const int ArmRings = 32;
        public const int ClawRings = 24;
        public const double DauR = 0.9, DauNgua = 0.4, DauVeCamera = 0.7, DauLechQuay = 1.02;
        public const double DauX = 0, DauY = 2.88, DauZ = -1.05;
        public const double Lech = 60, Ngon = 0.22;

        private static readonly double[][] s_than =
        {
            new[] { -0.95, 0.72, -0.72, 0.01 }, new[] { -1.34, 0.56, 0.12, 0.17 }, new[] { -0.92, 0.46, 1.08, 0.34 },
            new[] { 0.2, 0.52, 1.42, 0.46 }, new[] { 1.2, 0.6, 0.8, 0.54 }, new[] { 1.42, 0.66, -0.2, 0.58 },
            new[] { 0.82, 0.7, -1.16, 0.58 }, new[] { -0.2, 0.82, -1.38, 0.6 }, new[] { -1.12, 1.1, -0.88, 0.66 },
            new[] { -1.42, 1.56, 0.1, 0.72 }, new[] { -1.0, 2.04, 1.02, 0.78 }, new[] { 0.05, 2.52, 1.3, 0.82 },
            new[] { 0.4, 2.86, 0.62, 0.8 }, new[] { 0.15, 2.94, -0.05, 0.76 }, new[] { 0.05, 2.9, -0.65, 0.76 }
        };

        private static readonly double[] s_ngan = { 0.33, 0.405, 0.48, 0.56, 0.64, 0.715, 0.79, 0.86, 0.925 };
        private static readonly double[] s_xucTuS = { 0.62, 0.78, 1.05, 1.5, 3 };
        private static readonly double[] s_xucTuR = { 0.66, 0.55, 0.45, 0.38, 0.32 };

        /// <summary>Anchor order: N, S, E. Each tip as (game x, game z, height) from the pillar.</summary>
        public static readonly string[] AnchorIds = { "NEO-N", "NEO-S", "NEO-E" };

        public static readonly P4[] AnchorTips = { new(0, 6.26, 1.24), new(0.53, -5.7, 1.3), new(8.23, 0, 1.36) };

        /// <summary>Place along the body, 0 tail tip to 1 mouth, of each ring.</summary>
        public static readonly double[] BodyPlaces = Places();

        private struct Rest
        {
            public double V, X, Y, Z, R, K;
        }

        private static readonly double[] s_length = { 0 };
        private static readonly Rest[] s_rest = RestRings(out s_length[0]);

        public static double BodyLength => s_length[0];

        public static readonly double[] ArmPlaces = ArmRingPlaces();

        public static double Kep(double v, double a = 0, double b = 1) => Math.Max(a, Math.Min(b, v));

        public static double Mem(double v)
        {
            var t = Kep(v);
            return t * t * (3 - 2 * t);
        }

        public static double Goc(double g) => Math.Atan2(Math.Sin(g), Math.Cos(g));

        public static double Tron(double a, double b, double k) => a + (b - a) * k;

        public static P4 Tron(P4 a, P4 b, double k) => a + (b - a) * k;

        public static double LechDau(double nhin) => -DauLechQuay * Math.Cos(nhin);

        public static double NhipTho(double t)
        {
            var g = ((t % 2.8) + 2.8) % 2.8;
            return g < 1.2 ? Mem(g / 1.2) : g < 1.4 ? 1 : 1 - Mem((g - 1.4) / 1.4);
        }

        /// <summary>Catmull-Rom through the points, t from 0 to 1.</summary>
        public static P4 Cong(P4[] ds, double t)
        {
            var q = Kep(t) * (ds.Length - 1);
            var i = Math.Min(ds.Length - 2, (int)Math.Floor(q));
            var f = q - i;
            var b = ds[i];
            var c = ds[i + 1];
            var a = i > 0 ? ds[i - 1] : b * 2 - c;
            var d = i + 2 < ds.Length ? ds[i + 2] : c * 2 - b;
            return (b * 2 + (c - a) * f + (a * 2 - b * 5 + c * 4 - d) * (f * f) + (b * 3 - a - c * 3 + d) * (f * f * f)) * 0.5;
        }

        /// <summary>bienThan: one rest ring (x, y, z, r; k 0 lower body, 1 neck; v place) under a body pose.</summary>
        public static P4 Bien(in BossBody body, double x, double y, double z, double r, double k, double v)
        {
            var phong = body.Tho.HasValue ? NhipTho(body.Tho.Value - 0.35 * v) : 0;
            var g = body.GDuoi + body.Van + (body.GDau - body.GDuoi) * k;
            var squeeze = 1 - body.Siet * (1 - k);
            var c = Math.Cos(g) * squeeze;
            var s = Math.Sin(g) * squeeze;
            var h = y + (0.06 * phong + body.Ha) * (0.3 + 0.7 * k);
            return new P4(x * c - z * s + (body.NgaX * h) / 3, h, x * s + z * c + (body.NgaZ * h) / 3, r * (1 + 0.03 * phong));
        }

        public static void HangThan(in BossBody body, P4[] hang)
        {
            for (var i = 0; i < BodyRings; i++)
            {
                var q = s_rest[i];
                hang[i] = Bien(body, q.X, q.Y, q.Z, q.R, q.K, q.V);
            }
        }

        /// <summary>Where an arm grows out of the body towards (ux, uz).</summary>
        public static P4 GocXucTu(P4[] hang, double ux, double uz)
        {
            var hasCut = false;
            // cuts: X place on the body, Y distance from the pillar, Z height, W radius
            var ra = default(P4);
            var firstCut = default(P4);
            double giua = 0;
            var hasPrevious = false;
            double pAlong = 0, pAcross = 0, pv = 0;
            var pq = default(P4);
            for (var i = 0; i < BodyRings; i++)
            {
                var v = s_rest[i].V;
                if (v < 0.03 || v > 0.94)
                {
                    continue;
                }
                var q = hang[i];
                var along = q.X * ux + q.Z * uz;
                var across = q.Z * ux - q.X * uz;
                if (hasPrevious && (pAcross <= 0) != (across <= 0) && pAlong + along > 0)
                {
                    var f = pAcross / (pAcross - across);
                    var cut = new P4(pv + (v - pv) * f, pAlong + (along - pAlong) * f, pq.Y + (q.Y - pq.Y) * f, pq.W + (q.W - pq.W) * f);
                    if (!hasCut)
                    {
                        ra = firstCut = cut;
                        hasCut = true;
                    }
                    else
                    {
                        var k = Math.Max(1 - Mem((cut.X - 0.66) / 0.2), (1 - Mem((ra.X - 0.03) / 0.19)) * (1 - Mem((cut.X - 0.8) / 0.14)));
                        ra = Tron(ra, cut, k);
                        giua = 4 * k * (1 - k);
                    }
                }
                hasPrevious = true;
                pAlong = along;
                pAcross = across;
                pv = v;
                pq = q;
            }
            var xa = Math.Max(1.25 * NO, ra.Y);
            return new P4(ux * xa, ra.Z, uz * xa, Math.Max(0.5 * NO, ra.W) * (1 + 0.15 * giua));
        }

        /// <summary>Arm radius at s from its root, length L, root as thick as the skin r0.</summary>
        public static double DayTu(double s, double length, double r0, double ngon = Ngon)
        {
            // [-0.05, r0*0.9], [0.35, r0], the table, [max(L, 3.1), ngon]
            const int n = 8;
            double At(int i) => i == 0 ? -0.05 : i == 1 ? 0.35 : i < n - 1 ? s_xucTuS[i - 2] : Math.Max(length, 3.1);
            double R(int i) => i == 0 ? r0 * 0.9 : i == 1 ? r0 : i < n - 1 ? s_xucTuR[i - 2] : ngon;
            var j = 0;
            while (j < n - 2 && At(j + 1) < s)
            {
                j++;
            }
            return R(j) + (R(j + 1) - R(j)) * Kep((s - At(j)) / (At(j + 1) - At(j)));
        }

        private static double[] Places()
        {
            var doc = 44;
            var list = new System.Collections.Generic.List<double>();
            for (var i = 0; i <= doc; i++)
            {
                var v = i / (double)doc;
                if (!Array.Exists(s_ngan, n => Math.Abs(n - v) < 0.5 / doc))
                {
                    list.Add(v);
                }
            }
            foreach (var v in s_ngan)
            {
                list.Add(v - 0.008);
                list.Add(v);
                list.Add(v + 0.008);
            }
            list.Sort();
            return list.ToArray();
        }

        private static Rest[] RestRings(out double length)
        {
            var m = new P4[s_than.Length];
            for (var i = 0; i < m.Length; i++)
            {
                var q = s_than[i];
                m[i] = new P4(q[0], q[1], q[2], q[3]) * NO;
            }
            const int samples = 840;
            var ds = new P4[samples + 1];
            var s = new double[samples + 1];
            for (var i = 0; i <= samples; i++)
            {
                ds[i] = Cong(m, i / (double)samples);
                if (i > 0)
                {
                    var d = ds[i] - ds[i - 1];
                    s[i] = s[i - 1] + Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
                }
            }
            length = s[samples];
            var rest = new Rest[BodyPlaces.Length];
            for (var ring = 0; ring < rest.Length; ring++)
            {
                var v = BodyPlaces[ring];
                var q = Kep(v) * length;
                var i = 0;
                while (i < s.Length - 2 && s[i + 1] < q)
                {
                    i++;
                }
                var f = (q - s[i]) / (s[i + 1] - s[i]);
                var p = Tron(ds[i], ds[i + 1], f);
                // The web carries the control point index along the curve; a sample's index gives the same.
                var moc = Tron(i, i + 1, f) / samples * (m.Length - 1);
                rest[ring] = new Rest { V = v, X = p.X, Y = p.Y, Z = p.Z, R = p.W, K = Mem((moc - 6) / 6) };
            }
            return rest;
        }

        private static double[] ArmRingPlaces()
        {
            var list = new System.Collections.Generic.List<double>
            {
                -0.05, 0.35, 0.55, 0.7, 0.85, 1.6, 1.85, 2.6, 3.5, 4.5, 5.4, 5.8, 6.2, 6.6
            };
            foreach (var s in new[] { 1.0, 1.35, 2.2, 3.1, 4.0, 5.0 })
            {
                list.Add(s - 0.07);
                list.Add(s);
                list.Add(s + 0.07);
            }
            list.Sort();
            return list.ConvertAll(s => s / 6.6).ToArray();
        }
    }

    /// <summary>The body pose bienThan takes: headings of the lower body and the head, and how it coils and leans.</summary>
    public struct BossBody
    {
        public double GDau, GDuoi, Van, Siet, Ha, NgaX, NgaZ;
        public double? Tho;
    }
}
