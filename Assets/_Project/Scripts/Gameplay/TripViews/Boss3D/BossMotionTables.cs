namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The motion numbers of phase 1, web 164 trum-3d/bang-dong-tac.mjs. Picture only: hits, damage and warning
    /// times stay in the tables the rules read.
    /// </summary>
    public static class BossMotionTables
    {
        /// <summary>How a key is reached: soft both ends, speeding up, slowing down or even.</summary>
        public enum Ease { Soft, In, Out, Even }

        public readonly struct Key
        {
            public Key(double t, double v, Ease ease = Ease.Soft)
            {
                T = t; V = new P4(v, 0); Ease = ease; IsWall = false;
            }

            public Key(double t, double x, double y, double z, Ease ease = Ease.Soft, bool isWall = false)
            {
                T = t; V = new P4(x, y, z); Ease = ease; IsWall = isWall;
            }

            public double T { get; }
            public P4 V { get; }
            public Ease Ease { get; }

            /// <summary>X is the distance to the wall along the strike.</summary>
            public bool IsWall { get; }
        }

        private static Key K(double t, double v, Ease e = Ease.Soft) => new(t, v, e);
        private static Key V(double t, double x, double y, double z, Ease e = Ease.Soft) => new(t, x, y, z, e);
        private static Key Wall(double t, double y, double z, Ease e = Ease.Soft) => new(t, 0, y, z, e, true);

        /// <summary>Warning end, active time and when the limb is back, by attack: stab, whip, sweep.</summary>
        public static readonly double[] Bao = { 1, 1.1, 1.3 };
        public static readonly double[] Danh = { 0.25, 0.25, 0.3 };
        public static readonly double[] Het = { 2.05, 2.75, 2.4 };

        // Body by attack, in the order van, siet, ha, lao, cui, ham, rang.
        public static readonly Key[][][] Than =
        {
            new[]
            {
                new[] { K(0.15, 0), K(0.7, 35), K(0.8, 36), K(0.94, 46), K(0.965, 16, Ease.In), K(1, -15, Ease.Even), K(1.09, -15), K(1.25, -5), K(1.45, 20), K(1.75, 0) },
                new[] { K(0.15, 0), K(0.7, 0.08), K(0.88, 0.08), K(0.95, 0), K(1.25, 0), K(1.45, 0.06), K(1.75, 0) },
                new[] { K(0.15, 0), K(0.7, -0.12), K(0.88, -0.12), K(1, 0, Ease.In), K(1.75, 0) },
                new[] { K(0.15, 0), K(0.7, -0.3), K(0.8, -0.34), K(0.94, -0.62), K(1, 0.4, Ease.In), K(1.09, 0.45), K(1.25, 0.2), K(1.45, -0.25), K(1.75, 0) },
                new[] { K(0.15, 0), K(0.7, 12), K(0.8, 12), K(0.94, 20), K(1, -4, Ease.In), K(1.25, 0), K(1.45, -8), K(1.75, 0) },
                new[] { K(0, 1), K(0.15, 0.85), K(0.7, 0.76), K(0.92, 0.76), K(1, 1.18, Ease.In), K(1.25, 1.1), K(1.75, 1) },
                new[] { K(0, 0), K(0.7, 28), K(0.8, 28), K(0.94, 38), K(1, -16, Ease.In), K(1.25, -12), K(1.75, 0) }
            },
            new[]
            {
                new[] { K(0, 0) },
                new[] { K(0, 0) },
                new[] { K(0.2, 0), K(0.75, 0.17), K(0.95, 0.17), K(1.02, -0.22, Ease.In), K(1.17, -0.22), K(1.35, 0), K(2, 0) },
                new[] { K(0.2, 0), K(0.75, -0.75), K(0.95, -0.85), K(1.02, 0.7, Ease.In), K(1.1, 0.88, Ease.Even), K(1.17, 0.88), K(1.65, 0) },
                new[] { K(0.2, 0), K(0.75, -6), K(0.95, 10), K(1.1, 4), K(1.65, 0) },
                new[] { K(0.2, 1), K(0.75, 1.1), K(0.95, 0.8), K(1.05, 1.18, Ease.In), K(1.35, 1.05), K(1.65, 1) },
                new[] { K(0.2, 0), K(0.75, 28), K(0.98, 34), K(1.08, -16, Ease.In), K(1.3, -12), K(1.65, 0) }
            },
            new[]
            {
                new[] { K(0, 0), K(1.1, 35), K(1.24, 35), K(1.36, -20, Ease.Even), K(1.42, -20), K(2, 0) },
                new[] { K(0, 0), K(1.1, 0.06), K(1.24, 0.06), K(1.36, 0), K(2, 0) },
                new[] { K(0, 0), K(1.1, -0.1), K(1.36, 0), K(2, 0) },
                new[] { K(0, 0) },
                new[] { K(0, 0), K(1.1, 12), K(1.24, 12), K(1.36, 0), K(2, 0) },
                new[] { K(0, 1), K(1.1, 0.78), K(1.24, 0.78), K(1.36, 1.15), K(2, 1) },
                new[] { K(0, 0), K(1.1, 28), K(1.26, 32), K(1.36, -16, Ease.In), K(1.6, -10), K(2, 0) }
            }
        };

        public const double San = 0.4;

        // DAM: the stab.
        public static readonly P4 DamGoc = new(1.3, 0.3, 0.55);
        public const double DamNgap = -1.05;
        public static readonly Key[] DamNgon =
        {
            V(0, 1.7, 0.3, 0.4), V(0.15, 3.1, 0.4, 0.7), V(0.7, 3.2, 1.0, 1.9), V(0.8, 3.15, 1.0, 1.9), V(0.94, 2.1, 1.0, 2.25),
            V(0.965, 3.4, 0.3, 1.1, Ease.In), Wall(1, 0, San, Ease.Even), Wall(1.45, 0, San), V(1.75, 3.3, 0, 0.9), V(2.05, 1.7, 0.3, 0.4)
        };
        public static readonly Key[] DamKhuyu =
        {
            V(0, 1.5, 0.6, 0.45), V(0.15, 2.3, 1.3, 1.0), V(0.7, 1.0, 3.0, 2.3), V(0.8, 0.95, 3.05, 2.3), V(0.94, 0.1, 3.0, 2.5),
            V(0.965, 1.9, 1.7, 1.4, Ease.In), V(0.98, 2.6, 0, San, Ease.Even), V(1.25, 2.6, 0, San), V(1.45, 2.7, 0, 1.0),
            V(1.65, 2.3, 0.6, 1.1), V(2.05, 1.5, 0.6, 0.45)
        };
        public static readonly Key[] DamChum = { K(0.15, 0), K(0.7, 0.4), K(0.92, 1), K(0.97, 0.5), K(1, 0.2), K(1.5, 0.6), K(2, 1) };

        // QUET: the sweep.
        public static readonly Key[] QuetGoc = { K(0, 20), K(0.3, -30), K(1.1, -68), K(1.24, -70), K(1.36, 62, Ease.Even), K(1.42, 62), K(1.6, 82, Ease.Out), K(2.4, 82) };
        public static readonly Key[] QuetVuon = { K(0, 0), K(0.3, 0.6), K(1.1, 0.8), K(1.24, 0.8), K(1.3, 1), K(1.6, 1), K(2.4, 0) };
        public static readonly Key[] QuetTre = { K(1.2, 4), K(1.26, 15), K(1.38, 15), K(1.46, 4) };

        // QUAT: the whip. Points are (along, across, height).
        public const double QuatGoc = 1.2;
        public static readonly P4[] QuatDung = { new(1.6, -0.2, 1.1), new(2.5, -1.0, 2.4), new(2.5, -1.9, 4.1), new(1.3, -2.3, 5.4), new(-0.3, -2.3, 5.5), new(-1.4, -2.1, 4.6) };
        public static readonly Key[] QuatNga = { K(0.75, 0), K(0.95, 1) };
        public static readonly P4[] LuiDang = { new(1.5, 0, 1.0), new(2.9, 0, 1.2), new(4.0, 0, 2.2), new(4.2, 0, 3.6), new(3.4, 0, 4.6) };
        public const double LuiTu = 2.2, LuiLech = 88, LuiCho = 1.6, LuiDai = 1.8;

        // DUT: a torn arm.
        public const double DutKhung = 0.08, BatDai = 0.17, BatTre = 0.05, DutHet = 1.5, DutNhip = 0.27, DutTre = 1.6;
        public static readonly P4[] SauLung = { new(1.2, 1.2), new(1.5, 2.8), new(0.2, 4.2), new(-1.9, 4.0), new(-2.7, 2.9) };
        public static readonly Key[] DutBien = { K(0.3, 2.5), K(0.57, 1.8), K(0.84, 1.2), K(1.1, 0.3) };
        public static readonly Key[] Gam = { K(0, 0), K(0.08, 0), K(0.35, 1), K(1, 1), K(1.4, 0) };
        public const double NguaGam = 35, HaGam = 0.2, XoeGam = 30;

        // NGHI: no attack.
        public const double VungNhip = 3.5, VungNhipPhu = 2.3, VungRa = 2.9, VungNgang = 1.5, VungCao = 1.0;
        public const double Vong = 0.25, VongTho = 0.1, Rung = 0.03, RungYeu = 0.05, NhinToc = 240, NhinTre = 0.09;

        // TRUNG: an arm is hit.
        public const double TrungLech = 0.35, TrungDai = 0.45, TrungSong = 12, Ngoanh = 25, NgoanhNho = 8, NgoanhCach = 2.5, NgoanhToi = 0.12, NgoanhVe = 0.5;
    }
}
