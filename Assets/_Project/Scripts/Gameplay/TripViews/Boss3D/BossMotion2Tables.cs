using static Novent.Gameplay.TripViews.BossMotionTables;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The motion numbers of phase 2, web 164 trum-3d/bang-dong-tac-2.mjs. Picture only: hits, damage and warning
    /// times stay in the tables the rules read.
    /// </summary>
    public static class BossMotion2Tables
    {
        // YEN2, the numbers of one body pose.
        public const int Co = 0, S = 1, Ngua = 2, Dau = 3, Rut = 4, Ha = 5, Toi = 6, Van = 7, Lan = 8, Xoay = 9,
            Ham = 10, Rang = 11, Ngang = 12, Nang = 13, Thang = 14, Phong = 15, Count = 16;

        public static readonly double[] Yen = { 1, 0, 0, 0, 0, 0.12, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

        /// <summary>Attacks in table order.</summary>
        public const int ChargeLong = 0, ChargeRepeat = 1, ChargeWall = 2, Stab = 3, Tail = 4;

        public static readonly double[] Bao = { 1.25, 1.25, 1.4, 1, 1 };
        public static readonly double[] Danh = { 0, 0, 0, 0.25, 0.3 };
        public static readonly double[] Cuoi = { 0.3, 0.3, 0.25, 0.3, 0.25 };

        public static bool IsCharge(int attack) => attack <= ChargeWall;

        private static Key K(double t, double v, Ease e = Ease.Soft) => new(t, v, e);
        private static Key V(double t, double x, double y, double z, Ease e = Ease.Soft) => new(t, x, y, z, e);
        private static Key Wall(double t, double y, double z, Ease e = Ease.Soft) => new(t, 0, y, z, e, true);

        public readonly struct Track
        {
            public Track(int what, params Key[] keys)
            {
                What = what; Keys = keys;
            }

            public int What { get; }
            public Key[] Keys { get; }
        }

        private static Track T(int what, params Key[] keys) => new(what, keys);

        // The brake: body low, claws wide, mouth shut.
        private static readonly Track[] s_brake =
        {
            T(Co, K(0.35, 1), K(0.95, 0.88), K(1.15, 0.88), K(1.25, 1.02, Ease.In)),
            T(S, K(0.35, 0), K(0.95, 0.8), K(1.15, 0.8), K(1.25, 0, Ease.In)),
            T(Ha, K(0, 0.12), K(0.35, 0.22), K(0.95, 0.42), K(1.15, 0.42), K(1.25, 0.36)),
            T(Rut, K(0.35, 0), K(0.95, -0.4), K(1.15, -0.4), K(1.25, 0.3, Ease.In)),
            T(Dau, K(0, 0), K(0.95, -10), K(1.15, -10), K(1.25, -6)),
            T(Ham, K(0, 1), K(0.2, 0.85), K(0.95, 0.75), K(1.15, 0.75), K(1.25, 1.1)),
            T(Rang, K(0, 0), K(0.35, 8), K(0.95, 26), K(1.15, 30), K(1.25, -8)),
            T(Ngang, K(0, 0), K(0.35, 12), K(0.95, -60), K(1.15, -60), K(1.25, -10)),
            T(Thang, K(0.95, 0), K(1.25, 0.8)),
            T(Toi, K(1.15, 0), K(1.25, 0.1))
        };

        /// <summary>Body tracks by attack (THAN2).</summary>
        public static readonly Track[][] Than =
        {
            s_brake,
            s_brake,
            new[]
            {
                T(Co, K(0.8, 1), K(1.12, 0.85), K(1.3, 0.85), K(1.4, 1.05, Ease.In)),
                T(S, K(0.8, 0), K(1.12, 1), K(1.3, 1), K(1.4, 0, Ease.In)),
                T(Ngua, K(0, 0), K(0.3, 24), K(0.75, 24), K(1.1, -6), K(1.3, -6), K(1.4, 0)),
                T(Ha, K(0, 0.12), K(0.3, -0.05), K(0.75, -0.05), K(1.12, 0.5), K(1.3, 0.5), K(1.4, 0.36)),
                T(Dau, K(0, 0), K(0.15, 0), K(0.32, 34), K(0.75, 34), K(1.1, -20), K(1.4, -14)),
                T(Rut, K(0.8, 0), K(1.12, -0.6), K(1.3, -0.6), K(1.4, 0.3, Ease.In)),
                T(Ham, K(0.1, 1), K(0.22, 1.25), K(0.72, 1.25), K(1.0, 0.75), K(1.4, 0.78)),
                T(Rang, K(0.1, 0), K(0.25, 36), K(0.72, 36), K(1.05, 20), K(1.4, -10)),
                T(Ngang, K(0, 0), K(0.8, 25), K(1.12, 80), K(1.3, 80), K(1.4, 0, Ease.In)),
                T(Nang, K(0, 0), K(0.8, -25), K(1.3, -25), K(1.4, 0)),
                T(Thang, K(1.12, 0.2), K(1.3, 0.2), K(1.4, 1, Ease.In))
            },
            new[]
            {
                T(Van, K(0.35, 0), K(0.7, 30), K(0.8, 31), K(0.94, 38), K(1, -15, Ease.In), K(1.25, -10), K(1.75, 0)),
                T(Ha, K(0, 0.12), K(0.35, 0.27), K(1.45, 0.27), K(1.75, 0.12)),
                T(Toi, K(0.7, 0), K(0.94, -0.2), K(1, 0.3, Ease.In), K(1.25, 0.3), K(1.45, 0.1), K(1.75, 0)),
                T(Dau, K(0.35, 0), K(0.94, -8), K(1, 2), K(1.75, 0)),
                T(Ham, K(0, 1), K(0.7, 0.8), K(0.94, 0.76), K(1, 1.18, Ease.In), K(1.25, 1.1), K(1.75, 1)),
                T(Rang, K(0, 0), K(0.7, 26), K(0.94, 36), K(1, -16, Ease.In), K(1.25, -12), K(1.75, 0)),
                T(Ngang, K(0.35, 0), K(0.7, -20), K(1.45, -20), K(1.75, 0)),
                T(Nang, K(0.35, 0), K(0.7, -30), K(1.45, -30), K(1.75, 0)),
                T(Thang, K(0.35, 0), K(0.7, 0.7), K(1.45, 0.7), K(1.75, 0))
            },
            new[]
            {
                T(Xoay, K(0.3, 0), K(0.75, -40), K(0.92, -40), K(1.12, 160, Ease.Even), K(1.17, 162), K(1.3, 176), K(1.8, 360)),
                T(Ha, K(0, 0.12), K(0.75, 0.42), K(1.17, 0.42), K(1.8, 0.12)),
                T(Van, K(0.3, 0), K(0.75, 14), K(0.92, 14), K(1.02, -18), K(1.3, 0)),
                T(Dau, K(0.3, 0), K(0.75, -8), K(0.92, -8), K(1.02, 4), K(1.8, 0)),
                T(Ham, K(0, 1), K(0.75, 0.8), K(0.92, 0.78), K(1.0, 1.2, Ease.In), K(1.3, 1)),
                T(Rang, K(0, 0), K(0.75, 28), K(0.92, 34), K(1.0, -14, Ease.In), K(1.4, 0)),
                T(Ngang, K(0, 0), K(0.3, 0), K(0.75, -105), K(0.92, -110), K(1.02, -62, Ease.Even), K(1.12, -55), K(1.3, -20), K(1.45, 25), K(1.8, 0)),
                T(Nang, K(0, 0), K(0.3, 0), K(1.3, 0), K(1.5, 8), K(1.8, 0)),
                T(Thang, K(0, 0), K(0.3, 1), K(1.35, 1), K(1.8, 0))
            }
        };

        /// <summary>Numbers held while charging (LAO2), as (what, value), by charge.</summary>
        public static readonly (int what, double v)[][] Lao =
        {
            new[] { (Co, 1.08), (Ha, 0.3), (Toi, -0.6), (Rut, 0.2), (Dau, -8.0), (Ham, 1.1), (Rang, -10.0), (Thang, 1.0) },
            new[] { (Co, 1.08), (Ha, 0.3), (Toi, -0.6), (Rut, 0.2), (Dau, -8.0), (Ham, 1.1), (Rang, -10.0), (Thang, 1.0) },
            new[] { (Co, 1.08), (Ha, 0.3), (Toi, -0.6), (Rut, 0.2), (Dau, -18.0), (Ham, 0.78), (Rang, -12.0), (Thang, 1.0), (Lan, 15.0) }
        };

        /// <summary>Just stopped, seconds from the stop (HAM2).</summary>
        public static readonly Track[] Brake =
        {
            T(Toi, K(0, -0.6), K(0.12, 0.35, Ease.Out), K(0.4, 0)),
            T(Co, K(0, 1.05), K(0.12, 0.88), K(0.4, 1)),
            T(Ha, K(0, 0.3), K(0.12, 0.36), K(0.5, 0.12)),
            T(Dau, K(0, -6), K(0.12, -16), K(0.45, 0)),
            T(Ngang, K(0, 0), K(0.15, 0), K(0.32, 42), K(0.7, 0)),
            T(Thang, K(0, 1), K(0.2, 0.8), K(0.7, 0)),
            T(Ham, K(0, 1.1), K(0.3, 1)),
            T(Rang, K(0, -10), K(0.4, 0))
        };

        public const double BrakeShake = 12;

        // CHAN2: where claws rest [ahead, aside] and where they go [ahead, aside, height] from the body centre.
        public static readonly P4[] Rest = { new(2.2, 2.4, 0.03), new(2.7, -1.5, 0.03), new(1.1, -2.8, 0.03) };
        public static readonly P4[] Spread = { new(0.6, 3.5, 1.0), new(1.0, -3.1, 0.9), new(-1.2, -3.2, 1.0) };
        public static readonly P4[] Squeeze = { new(0.7, 1.7, 0.7), new(1.2, -1.2, 0.5), new(-0.9, -1.6, 0.8) };

        /// <summary>Braced against the wall, C1 and C2 only.</summary>
        public static readonly P4[] Brace = { new(3.5, 1.2, 1.2), new(3.5, -1.0, 0.8) };

        public static readonly P4[] Flung = { new(2.9, 2.2, 2.2), new(2.9, -1.8, 1.6), new(2.0, -2.6, 2.2) };
        public static readonly P4 SweepC1 = new(3.5, 0.8, 0.5), SweepC3 = new(0.6, -2.6, 0.8), Pivot = new(0.6, -0.3, 0.03);
        public const double StepTime = 0.3, StepQuick = 0.1, StepHeight = 0.5, StepSlack = 0.55, StepMost = 2.3, StepLead = 1.1;

        // LO: rammed, then sitting with the core showing, seconds from the ram.
        public const double LoKhung = 0.08, LoNgoi = 0.42, LoQua = 1.08, LoHet = 0.6, LoVoTu = 0.12, LoVoToi = 0.32;
        public const double LoCao = 0.6, LoNgucCam = 35, LoDaoDo = 4, LoDaoNhip = 1.6, LoDaoDau = 12, LoTinh = 0.5;

        /// <summary>When C2 lands, and with how many seconds left C1 and C3 grab the floor.</summary>
        public static readonly double[] LoCam = { 0.3, 0.46, 0.2 };

        // KHEP: a crack ends the sitting.
        public const double KhepVoTu = 0.05, KhepVoToi = 0.2, KhepSap = 0.35;
        public static readonly Key[] KhepHam = { K(0, 1), K(0.08, 1.2), K(0.25, 1) };
        public static readonly Key[] KhepNgua = { K(0, 0), K(0.05, -10), K(0.35, 0) };

        // ROI: leaving the nest, seconds from the last anchor breaking.
        public const double LeaveEnd = 2, LeaveOff = 0.75, LeavePillar = 1.3, LeaveLand = 1.5, LeaveAway = 3.2, LeaveTop = 5;
        public const double DropArmour = 1.12, GrowFrom = 1.12, GrowTo = 1.32, LeavePuff = 1.15;
        public const double LiftHigh = 3.5, LiftFrom = 1.52, LiftTo = 1.88;

        /// <summary>How far along the new path the head and the tail tip are.</summary>
        public static readonly Key[] LeaveHead = { K(0.75, 0), K(1.1, 0.42, Ease.In), K(1.3, 0.8, Ease.Even), K(1.5, 1, Ease.Out) };

        public static readonly Key[] LeaveTail = { K(0.75, 0), K(1.02, 0.12, Ease.In), K(1.3, 0.72, Ease.Even), K(1.5, 1, Ease.Out) };

        /// <summary>Rearing, roaring and settling once landed.</summary>
        public static readonly Track[] Roar =
        {
            T(Ngua, K(1.5, 0), K(1.6, 30), K(1.78, 30), K(2, 0)),
            T(Dau, K(1.5, -10), K(1.6, 18), K(1.78, 18), K(2, 0)),
            T(Ham, K(1.5, 1), K(1.58, 1.25), K(1.78, 1.25), K(2, 1)),
            T(Rang, K(1.5, 0), K(1.6, 38), K(1.78, 38), K(2, 0)),
            T(Ha, K(1.42, 0.12), K(1.5, 0.37), K(1.6, 0), K(1.78, 0), K(2, 0.12)),
            T(Phong, K(1.5, 1.15), K(1.72, 1.15), K(1.95, 1)),
            T(Nang, K(1.5, 0), K(1.55, -30), K(1.75, -30), K(2, 0)),
            T(Thang, K(1.5, 0.3), K(1.55, 0.7), K(1.75, 0.7), K(2, 0))
        };

        // CHET and XAC: dying, seconds from the core breaking, and the pose the corpse keeps.
        public const double DeathEnd = 1.75, CorpseTilt = -10, CorpseTurn = 22;
        public const double DeathHoldAt = 0.42, DeathHoldWobble = 5, DeathHoldHz = 0.9;
        public const double DeathStepNear = 2, DeathStepSeconds = 0.8, DeathStepBob = 0.16;

        public static readonly P4[] DeathStepClaws = { new(2.3, 2.1, 0), new(2.3, -2, 0) };

        public static readonly Track[] Death =
        {
            T(Ngua, K(0.1, 0), K(0.28, 14), K(0.45, 4)),
            T(Dau, K(0.1, 0), K(0.28, 26), K(0.5, -6)),
            T(Lan, K(0, 0)),
            T(Ha, K(0.1, 0.12), K(0.3, 0.05)),
            T(Phong, K(1.1, 1), K(1.6, 0.95)),
            T(Thang, K(0, 0)),
            T(Nang, K(0, 0)),
            T(Ngang, K(0, 0)),
            T(Ham, K(0.1, 1), K(0.25, 1.25), K(1.1, 0.85), K(1.6, 0.7)),
            T(Rang, K(0.1, 0), K(0.25, 34), K(1.0, 0), K(1.5, -30))
        };

        public static readonly Key[] DeathDoors = { K(0.1, 1), K(0.3, 1.4), K(0.45, 1.4), K(0.8, 1.75) };
        public static readonly Key[] DeathFall = { K(DeathHoldAt, 0), K(1.05, 1, Ease.In), K(1.12, 0.94), K(1.24, 1) };
        public static readonly Key[] DeathHead = { K(0.62, 0), K(1.24, 1, Ease.In), K(1.32, 0.93), K(1.45, 1) };
        public static readonly Key[] DeathPale = { K(0.7, 0), K(1.6, 1) };
        public static readonly Key[] DeathWings = { K(0.4, 0), K(1.0, 1) };

        /// <summary>Claw tips while it goes down, (ahead, aside, height); the last is where they lie.</summary>
        public static readonly Key[][] DeathClaws =
        {
            new[] { V(0.1, 2.6, 3.2, 2.6), V(0.5, 2.8, 2.6, 2.4), V(1.1, 2.8, 0.7, 0.12, Ease.In) },
            new[] { V(0.1, 2.3, -1.9, 0), V(0.5, 2.4, -2.0, 0), V(1.0, 2.0, -2.7, 0.12, Ease.In) },
            new[] { V(0.1, 1.6, -3.4, 2.2), V(0.45, 1.4, -3.4, 1.4), V(1.05, -2.6, 0.5, 0.12, Ease.In) }
        };

        public static readonly P4[] CorpseBody =
        {
            new(-2.4, 0.06, 2.85), new(-2.9, 0.26, 2.2), new(-2.75, 0.5, 1.45), new(-1.95, 0.8, 0.8), new(-1.0, 1.05, 0.35),
            new(-0.1, 1.24, 0.1), new(0.85, 1.3, 0.05), new(1.7, 1.25, -0.15), new(2.35, 1.15, -0.65)
        };

        public static readonly P4 CorpseHead = new(2.65, 1.02, -1.25);
        public static readonly P4 CorpseSide = new(0, -0.77, -0.64);
        public static readonly P4[] CorpseShoulders = { new(0.9, 0.7, -0.95), new(-0.35, 0.75, -0.95), new(0.1, 2.1, 0.5) };

        /// <summary>Where the two shell doors come to lie, body axes.</summary>
        public static readonly P4[] CorpseWings = { new(-3.2, 0.4, -0.7), new(3.3, 0.4, 2.3) };

        // DAM2: the stab of C1, points (ahead, aside, height) along the lane.
        public const double DamXa = 10.7, DamMong = 1.62, DamTruGan = 1.5, DamTruCao = 3.3, DamTruTon = 1.6;

        public static readonly Key[] DamMui =
        {
            V(0, 2.2, 2.4, 0.1), V(0.35, 1.9, 2.3, 1.2), V(0.7, 1.5, 1.7, 2.1), V(0.8, 1.45, 1.7, 2.1), V(0.94, 0.6, 1.7, 2.3),
            V(0.965, 2.6, 0.9, 1.5, Ease.In), Wall(1, 0, 0.4, Ease.Even), Wall(1.45, 0, 0.4), V(1.75, 3.4, 1.4, 1.0), V(2.05, 2.2, 2.4, 0.1)
        };

        public static readonly Key[] DamKhuyu =
        {
            V(0, 0.9, 2.1, 2.4), V(0.35, 0.3, 2.3, 2.5), V(0.7, -0.7, 1.9, 2.7), V(0.94, -1.1, 1.9, 2.8), V(0.965, 0.6, 1.5, 2.1, Ease.In),
            V(0.98, 2.4, 0.2, 0.7, Ease.Even), V(1.25, 2.4, 0.2, 0.6), V(1.45, 2.4, 0.4, 1.4), V(2.05, 0.9, 2.1, 2.4)
        };
    }
}
