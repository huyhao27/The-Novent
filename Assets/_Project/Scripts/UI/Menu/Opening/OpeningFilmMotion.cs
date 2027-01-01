using System;
using System.Collections.Generic;
using static System.Math;

namespace Novent.UI.Menu.Opening
{
    /// <summary>Web 164's composition in 1774 x 887 art coordinates, positive Y down.</summary>
    public sealed class OpeningFilmMotion
    {
        public const double Width = 1774;
        public const double Height = 887;
        private const double Explosion = 1.1;
        private const double Impact = 2.3;
        private const double MidX = Width / 2;
        private const double MidY = Height / 2;
        private const int Dark = 0x0B0418;
        private const int Frost = 0xE9E0F8;
        private const int Flash = 0xFFF4DC;
        private const int Red = 0xC8102A;
        private const string Fog = "FILM_Fog";
        private const string Ship = "FILM_C4_Ship";
        private const string Station = "FILM_C5_Station";
        private const string Fire = "FILM_C4_Fire";
        private const string Smoke = "FILM_C6_Smoke";

        private static readonly string[] s_rocks =
        {
            "FILM_C5_Rock_1", "FILM_C5_Rock_2", "FILM_C5_Rock_3", "FILM_C5_Rock_4",
            "FILM_C5_Rock_5", "FILM_C5_Rock_6", "FILM_C5_Rock_7", "FILM_C5_Rock_8"
        };
        private static readonly string[] s_jets = { "FILM_C6_Jet_1", "FILM_C6_Jet_2", "FILM_C6_Jet_3" };
        private static readonly string[] s_puffs = { "FILM_C6_Puff_1", "FILM_C6_Puff_2", "FILM_C6_Puff_3" };
        private static readonly string[] s_sparks = { "FILM_C6_Sparks_1", "FILM_C6_Sparks_2", "FILM_C6_Sparks_3" };

        private static readonly (double X, double Y, double Radius)[] s_pods =
        {
            (395, 402, 30), (440, 408, 34), (500, 415, 40), (580, 420, 48),
            (668, 428, 56), (765, 436, 66), (870, 446, 78)
        };
        internal static readonly (double X, double Y)[] Glass =
        {
            (500, 735), (490, 690), (550, 560), (700, 395), (870, 235), (1010, 135),
            (1120, 70), (1240, 35), (1500, 12), (1650, 12), (1745, 40), (1770, 90),
            (1770, 250), (1720, 440), (1640, 590), (1560, 680), (1440, 745), (1240, 770),
            (1190, 725), (1110, 705), (830, 690), (640, 705), (560, 745)
        };
        private static readonly (double X, double Y, double Size)[] s_exhausts =
        {
            (214, 235, 0.5), (233, 253, 0.6), (255, 273, 0.8), (285, 295, 0.9), (319, 319, 0.95),
            (356, 341, 1), (404, 363, 1.05), (466, 387, 1.15), (723, 471, 1.3), (764, 499, 1.15),
            (802, 521, 1.05), (846, 544, 1.05), (903, 567, 1), (961, 594, 1), (1017, 619, 0.95),
            (1068, 643, 0.85), (1112, 665, 0.75), (1155, 684, 0.6), (1191, 700, 0.45)
        };
        private static readonly (double At, double X, double Y, double Size)[] s_smallBlasts =
        {
            (0.35, 700, 520, 0.16), (0.72, 1000, 372, 0.2)
        };
        private static readonly (string Art, double X, double Y, double EndX, double EndY, double Turn, double Reach)[] s_fragments =
        {
            ("FILM_C4_Wing_Upper", 716, 372, 668, 306, -5, 1.9), ("FILM_C4_Wing_Lower", 886, 464, 946, 536, 4, 1.9),
            ("FILM_C4_Fragment_1", 886, 420, 868, 424, -7, 1), ("FILM_C4_Fragment_2", 860, 420, 820, 470, 38, 1.7),
            ("FILM_C4_Fragment_3", 800, 440, 676, 520, -46, 1.6), ("FILM_C4_Fragment_4", 900, 400, 936, 300, 52, 1.8),
            ("FILM_C4_Fragment_5", 790, 450, 716, 610, -70, 1.7), ("FILM_C4_Fragment_6", 930, 410, 1060, 380, 34, 1.6),
            ("FILM_C4_Fragment_7", 960, 400, 1130, 296, -60, 1.8)
        };
        private static readonly (int Art, double X, double Y, double Vx, double Vy, double Size, double Spin)[] s_debris =
        {
            (1, 300, 640, 46, -10, 0.5, 22), (2, 620, 170, 60, 12, 0.42, -30), (3, 1500, 210, 34, 16, 0.62, 18),
            (7, 210, 330, 40, 14, 0.6, -12), (6, 1380, 690, 52, -14, 0.62, 26), (8, 760, 740, 74, -20, 0.6, -40),
            (5, 420, 480, 66, 6, 0.75, 30), (4, 1620, 520, 44, -8, 0.5, -24),
            (3, -260, 900, 190, -26, 2.3, 10), (1, 1900, -60, 120, 22, 2.1, -9)
        };
        private static readonly (int Art, double X, double Y, double Size, double Turn, double Depth)[] s_nearRocks =
        {
            (5, 120, 850, 1.7, -30, 1), (4, 1690, 830, 1.6, 20, 1), (1, 60, 90, 1.1, 0, 0.8),
            (3, 1740, 120, 0.9, 40, 0.8), (6, 420, 800, 0.7, 10, 0.5), (7, 1330, 720, 0.6, -14, 0.5)
        };
        private static readonly (double X, double Y, double X2, double Y2, double Size, double Cough, double End)[] s_brakes =
        {
            (150, 339, 146, 366, 0.22, 0.95, 1.85), (396, 325, 390, 377, 0.46, 1.75, 2.75),
            (750, 330, 747, 394, 0.62, 2.65, 3.7)
        };
        private static readonly (double Turn, double Size)[] s_impactSparks = { (-60, 1.2), (20, 1), (-130, 0.9) };
        private static readonly double[] s_ignitions = { 0.35, 0.47, 0.6 };

        public enum Shape { Sprite, Rect, Radial, Trail, Exhaust, BottomShade, Frost }
        public enum Blend { Over, Add, Multiply }

        public struct Layer
        {
            public string Art;
            public Shape Kind;
            public Blend Blending;
            public double X, Y, Width, Height, Turn, Alpha, PivotX, PivotY, Edge;
            public int Color;
            public bool IsSized, IsGlass, IsScreen;
        }

        private readonly List<Layer> _layers = new(260);
        private bool _isGlass;
        public IReadOnlyList<Layer> Layers => _layers;
        public (double X, double Y, double Zoom, double Turn) Camera { get; private set; }

        public void Sample(int scene, double seconds, bool reduced)
        {
            var t = Clamp(seconds, 0, OpeningFilmClock.Duration(scene));
            _layers.Clear();
            switch (scene)
            {
                case 1: Sleep(t, reduced); break;
                case 2: Departure(t, reduced); break;
                case 3: Evacuation(t, reduced); break;
                case 4: Breakup(t, reduced); break;
                case 5: DebrisField(t, reduced); break;
                case 6: Brakes(t, reduced); break;
                case 7: Adrift(t, reduced); break;
                case 8: Wake(t, reduced); break;
            }
        }

        private void Sleep(double t, bool reduced)
        {
            var progress = t / 5.5;
            var drift = reduced ? 0 : progress;
            SetCamera(Lerp(MidX, 960, progress), Lerp(MidY, 440, progress), reduced ? 1.06 : Lerp(1.02, 1.12, Smooth(progress)));
            Art("FILM_C1_Background", MidX - 26 * drift, MidY, 1.06);
            for (var i = 0; i < s_pods.Length; i++)
            {
                var (x, y, radius) = s_pods[i];
                Glow(x, y, radius, 0x0E0628, 0.8 * Range(t, 0.9 + i * 0.42, 1.3 + i * 0.42), Blend.Over, 0.6);
            }
            Mist(260 + 60 * drift, 800, 1000, 300, 0.32);
            Mist(560 - 80 * drift, 700, 700, 220, 0.24);
            Art("FILM_C1_Pod", PodX(MidX), MidY * 0.8, 0.8);
            _isGlass = true;
            var press = Smooth(Range(t, 0.35, 0.8));
            var release = Smooth(Range(t, 3.1, 4.3));
            Art("FILM_C1_Hand", PodX(1105 + 20 * release), (470 + 150 * release) * 0.8,
                0.8 * Lerp(Lerp(1.12, 1, press), 0.86, release), turn: 8 * release, alpha: press * (1 - release) * 0.96);
            var frost = Smooth(Range(t, 0.6, 4.9));
            Add(new Layer
            {
                Art = "FILM_C1_Frost", Kind = Shape.Frost, X = PodX(1130), Y = 390 * 0.8,
                Width = 1200 * 1.2 * 0.8, Height = 600 * 1.42 * 0.8, IsSized = true, Turn = -8,
                PivotX = 0.5, PivotY = 0.5, Alpha = 0.95, Edge = Lerp(700, 250, frost), Blending = Blend.Add, Color = 0xFFFFFF
            });
            Mist(PodX(1000 + 120 * drift), 240, 1200, 720, 0.5 * frost, -20);
            Mist(PodX(1300 - 120 * drift), 448, 1200, 640, 0.62 * frost, 14);
            Box(MidX, MidY, Width, Height, 0xD6C8F0, 0.42 * Smooth(Range(t, 2.6, 5)));
            _isGlass = false;
            Add(new Layer { Kind = Shape.BottomShade, X = MidX, Y = (640 + Height) / 2,
                Width = Width, Height = Height - 640, Edge = 72 / (Height - 640),
                PivotX = 0.5, PivotY = 0.5, Color = 0x0C0520, Alpha = 1 });
            Mist(700 + 60 * drift, 730, 1500, 190, 0.26);
            Mist(1350 - 50 * drift, 745, 1300, 170, 0.22);
            Fade(Dark, 1 - Range(t, 0, 0.5));
            Fade(Frost, Smooth(Range(t, 4.7, 5.5)));
        }

        private void Departure(double t, bool reduced)
        {
            SetCamera(MidX, MidY, 1.02);
            var v = reduced ? 0.6 : Smooth(t / 5);
            var size = Lerp(1.3, 0.92, v);
            var x = Lerp(720, 830, v);
            var y = Lerp(500, 455, v);
            Art("FILM_C2_Background", MidX - 20 * v, MidY, 1.08);
            Art("FILM_C2_Earth", Lerp(1640, 1500, v), Lerp(120, 205, v), Lerp(0.42, 0.36, v), turn: -4 * v);
            Exhaust(t, t - 1, x, y, size);
            Art(Ship, x, y, size);
            Exhaust(t, (t - 1) * 0.9, x, y, size * 0.999);
            for (var i = 0; i < 7; i++)
            {
                var distance = t * (14 + 10 * Noise(i)) + 60 * Noise(i, 1);
                var angle = 2.2 + 1.3 * Noise(i, 2);
                Box(x + (-120 + 420 * Noise(i, 3)) * size + Cos(angle) * distance + 1.5,
                    y + (150 + 120 * Noise(i, 4)) * size + Sin(angle) * distance + 1.5, 3, 3,
                    0xFFD696, 0.5 + 0.5 * Sin(t * 5 + i));
            }
            if (t < 1.9)
            {
                Art("FILM_C2_Rim", Lerp(520, -900, Smooth(t / 1.9)), Lerp(300, 60, t / 1.9), 3.1, turn: 4);
            }
            Fade(Frost, 1 - Range(t, 0, 0.5));
            Fade(Red, 0.34 * Range(t, 4.45, 4.7) * (0.6 + 0.4 * Cos(t * 20)));
        }

        private void Exhaust(double t, double ignition, double x, double y, double scale)
        {
            for (var i = 0; i < s_exhausts.Length; i++)
            {
                var (mouthX, mouthY, size) = s_exhausts[i];
                var delay = i < 8 ? 7 - i : i - 8;
                var heat = Smooth(Unit((ignition - delay * 0.13) / 0.7));
                var length = 430 * size * heat * (0.94 + 0.06 * Sin(t * 31 + i * 2));
                Add(new Layer
                {
                    Kind = Shape.Exhaust, Blending = Blend.Add, X = x + (mouthX - 768) * scale, Y = y + (mouthY - 512) * scale,
                    Width = (length + 6) * scale, Height = 30 * size * scale, PivotX = 6 / (length + 6), PivotY = 0.5,
                    Turn = -0.262 * 180 / PI, Alpha = heat, Color = 0xFFFFFF
                });
            }
        }

        private void Evacuation(double t, bool reduced)
        {
            var progress = t / 5.5;
            SetCamera(Lerp(MidX, 960, progress) + (reduced ? 0 : 2 * Sin(t * 61)),
                Lerp(MidY, 480, progress) + (reduced ? 0 : 2 * Cos(t * 53)), Lerp(1.04, 1.12, Smooth(progress)));
            var v = reduced ? 0.5 : progress;
            var cx = Lerp(30, -70, v);
            var cy = Lerp(20, -70, v);
            var alarm = 0.5 + 0.5 * Cos(t * 7.5);
            Art("FILM_C2_Background", MidX + 60 - 60 * v, MidY - 30 * v, 1.18, alpha: 0.75);
            Art("FILM_C3_Hull", MidX + cx, MidY + cy, 1.04);
            Art("FILM_C3_Hull", MidX + cx, MidY + cy, 1.04, alpha: 0.45 * alarm, blend: Blend.Add);
            for (var i = 0; i < 110; i++)
            {
                var u = 0.02 + 0.92 * Noise(i);
                var age = t - (0.3 + i % 4 * 1.1 + 0.7 * Noise(i, 1));
                if (age < 0 || age >= 3.6)
                {
                    continue;
                }
                var mx = Lerp(20, 1600, u) + cx;
                var my = 377 + 480 * u * (1 - u) * 0.98 + 88 * u + cy;
                var angle = Lerp(2.55, 0.32, u) + 0.12 * (Noise(i, 2) - 0.5);
                var depth = Noise(i, 3);
                var distance = (150 + 330 * depth) * age * (1 + 0.28 * age);
                Streak(mx + Cos(angle) * distance, my + Sin(angle) * distance, angle, Min(distance, 170 + 420 * depth),
                    1.2 + 2.6 * depth, 0xFFF4DC, 1 - Range(age, 2.4, 3.6));
                if (age < 0.16)
                {
                    Glow(mx, my, 4 + 16 * age, 0xFFFAF0, 1 - age / 0.16, Blend.Add, 0.95);
                }
            }
            var k = Max(0, t - 1.1);
            if (k > 0)
            {
                var e = 1 - Exp(-k * 1.1);
                var x = Lerp(960 + cx, 1240, e) + 30 * k;
                var y = Lerp(478 + cy, 600, e) + 8 * k;
                Streak(x, y, Atan2(0.51, 0.86), 640 * Unit(k / 0.8), 7 + Sin(t * 40), 0xFFF0C8, 0.95);
                Art(Station, x, y, Lerp(0.03, 0.1, e), turn: reduced ? 0 : -8 + 6 * Sin(t * 3));
            }
            Fade(Red, 0.3 * (1 - Range(t, 0, 0.4)));
            Fade(Red, 0.07 * alarm);
            Fade(Flash, Smooth(Range(t, 5.1, 5.5)));
        }

        private void Breakup(double t, bool reduced)
        {
            var age = t - Explosion;
            var spread = 0.5 * EaseOut(Unit(age / 1.8)) + 0.09 * Max(0, age);
            var pull = EaseOut(Range(t, Explosion, Explosion + 0.55));
            var follow = Smooth(Range(t, 6, 7));
            var shake = reduced || age <= 0 ? 0 : 9 * Max(0, 1 - age / 0.8);
            SetCamera(Lerp(Lerp(880, MidX, pull), 1500, follow) + shake * Sin(t * 71),
                Lerp(Lerp(430, MidY, pull), 390, follow) + shake * Cos(t * 83), Lerp(Lerp(1.42, 1.05, pull), 2.1, follow));

            Art("FILM_C4_Background", MidX, MidY, 1.12);
            foreach (var (at, x, y, size) in s_smallBlasts)
            {
                var k = t - at;
                if (k > 0 && k < 1.2)
                {
                    Blast(x, y, size * EaseOut(Unit(k / 0.35)), k * 14, 1 - Range(k, 0.5, 1.2));
                }
            }
            if (age >= 0)
            {
                Blast(869, 425, Lerp(0.12, 1, EaseOut(Unit(age / 1.3))) * (1 + 0.09 * Unit(age / 6)),
                    age * 1.2, 1 - 0.72 * Range(age, 1.8, 5.4));
            }
            var cooling = Range(age, 2, 5.6);
            Glow(869, 425, 560, (255 << 16) | ((int)(200 - 80 * cooling) << 8) | (int)(120 - 85 * cooling),
                cooling, Blend.Multiply, 40.0 / 560);
            var smoke = Range(age, 2.4, 5.8);
            Glow(869, 425, 120 + 300 * smoke, 0x180822, 0.9 * smoke, Blend.Over);
            Shockwave(age, 1, 1);
            Shockwave(age - 0.35, 0.52, 0.45);
            EscapeTrails(t, age);
            if (age < 0.12)
            {
                Art(Ship, 884, 432, 0.52, turn: reduced ? 0 : Sin(t * 60) * 0.25 * Range(t, 0.3, Explosion));
                Art(Fire, 884, 430, 0.5 * Range(t, 0.1, Explosion), 0.05, -32, 0.9, Blend.Add, 0.49, 0.473);
            }
            else
            {
                for (var i = 0; i < s_fragments.Length; i++)
                {
                    var (art, x, y, endX, endY, turn, reach) = s_fragments[i];
                    Art(art, Lerp(x, endX, spread * reach), Lerp(y, endY, spread * reach), 0.46,
                        turn: turn * (i < 2 ? spread * 1.9 : spread + 0.16 * age));
                }
            }
            Art("FILM_C4_Fragment_4", 90 + 22 * spread, 806 - 16 * spread, 0.62, turn: 24 + 20 * spread);
            Fade(Flash, 1 - Range(t, 0, 0.3));
            Fade(Flash, 0.95 * Range(t, Explosion - 0.06, Explosion) * (1 - Range(t, Explosion + 0.08, Explosion + 0.6)));
            Fade(Dark, Range(t, 6.55, 7));
        }

        private void EscapeTrails(double t, double blastAge)
        {
            var wave = EaseOut(Unit(blastAge / 3.4));
            for (var i = 0; i < 66; i++)
            {
                var escapes = i >= 61;
                var angle = escapes ? Lerp(-0.3, 0.02, (i - 61) / 4.0) : Noise(i) * 6.283;
                var start = -1.4 + Noise(i, 1) * 1.6;
                var age = t - start;
                if (age < 0)
                {
                    continue;
                }
                var before = 120 + (escapes ? 200 * Min(age, Explosion - start) : Lerp(60, 150, Noise(i, 2)) * age);
                var distance = escapes ? Lerp(before, 800 - (65 - i) * 20, wave) + 6 * Max(0, blastAge) : before;
                var x = 869 + Cos(angle) * distance;
                var y = 425 + Sin(angle) * 0.62 * distance;
                var overtaken = escapes ? 0 : Max(0, 700 * wave - distance);
                var loss = Unit(overtaken / 120);
                var length = (escapes ? 95 : 60) * (1 - loss);
                if (length > 2)
                {
                    var dy = Sin(angle) * 0.62;
                    Streak(x, y, Atan2(dy, Cos(angle)), length * Sqrt(Cos(angle) * Cos(angle) + dy * dy),
                        i == 65 ? 3.6 : 2, escapes ? 0xFFD68C : 0xFFE2BE, escapes ? 1 : 0.9);
                }
                if (overtaken > 0)
                {
                    var radius = 7 * Sin(PI * Unit(overtaken / 260)) + 1.7 * (1 - Range(overtaken, 80, 520));
                    Glow(x, y, radius, loss < 0.5 ? 0xFFE9B0 : 0xF0641E,
                        1 - 0.8 * Range(overtaken, 60, 420), Blend.Add, 0.92);
                }
            }
        }

        private void DebrisField(double t, bool reduced)
        {
            var drift = reduced ? 0.4 : t / 5.5;
            var spin = reduced ? 0 : 74 * t + 10 * Pow(Max(0, t - Impact), 1.3);
            var shake = t > Impact && !reduced ? Exp(-(t - Impact) * 5) : 0;
            var close = Smooth(Range(t, 4.7, 5.5));
            SetCamera(Lerp(MidX + 14 * shake * Sin(t * 80), 1120, close), Lerp(MidY + 14 * shake * Cos(t * 73), 400, close),
                Lerp(Lerp(1.03, 1.1, t / 5.5), 3.2, close * close), reduced ? 0 : 1.2 * Sin(t * 0.8));
            Art("FILM_C5_Background", MidX - 30 * drift, MidY + 8 * drift, 1.1);
            Mist(700 + 90 * drift, 560, 1900, 700, 0.12);
            DrawDebris(0, 8, t);
            var x = 975 + 26 * t + 34 * shake;
            var y = 420 - 5 * t - 16 * shake;
            for (var i = 0; i < 22; i++)
            {
                var u = i * 0.085;
                var angle = Radians(spin) - u * 3.1;
                var radius = 250 + 330 * u;
                Mist(x - 120 * u + Cos(angle + 2.4) * radius, y + 16 * u + Sin(angle + 2.4) * radius * 0.75,
                    120 + 130 * u, 60 + 70 * u, 0.34 * (1 - i / 22.0), angle * 180 / PI);
            }
            Art(Station, x, y, 0.56, turn: spin);
            var age = t - Impact;
            Art(s_rocks[1], Lerp(1900, x + 250, Unit(1 + age / 0.9)) + 260 * Max(0, age),
                Lerp(120, y - 90, Unit(1 + age / 0.9)) - 210 * Max(0, age), 0.55, turn: 160 * t);
            if (age > 0 && age < 0.7)
            {
                var fade = 1 - age / 0.7;
                Glow(x + 230, y - 80, 260, 0xFFBE5A, 0.8 * fade);
                foreach (var (turn, size) in s_impactSparks)
                {
                    Art(s_sparks[Min(2, (int)(age * 4))], x + 230, y - 80, size * (0.8 + age),
                        turn: turn, alpha: fade, blend: Blend.Add, pivotX: 0.05, pivotY: 0.22);
                }
            }
            DrawDebris(8, s_debris.Length, t);
            Fade(Dark, 1 - Range(t, 0, 0.45));
            Fade(Dark, Smooth(Range(t, 5.1, 5.5)));
        }

        private void Brakes(double t, bool reduced)
        {
            const double crack = 4.6;
            var spin = reduced ? 0 : 20 * t - 0.9 * t * t;
            var shake = 0.0;
            if (!reduced)
            {
                foreach (var at in s_ignitions)
                {
                    shake += t > at ? Exp(-(t - at) * 6) : 0;
                }
                shake += t > crack ? 1.6 * Exp(-(t - crack) * 5) : 0;
            }
            SetCamera(MidX + 6 * shake * Sin(t * 77), MidY + 14 * (1 - Range(t, crack, 6)) + 6 * shake * Cos(t * 69),
                Lerp(1.12, 1.04, Smooth(Range(t, crack, 6))), reduced ? 0 : 0.8 * Sin(t * 0.9));

            Art("FILM_C6_Stars", 560, 1330, 1.6, turn: spin);
            Orbit("FILM_C4_Fragment_2", 560, 1330, -128, spin, 2.1, 1010, 0.5, 5, 0.75);
            Orbit("FILM_C4_Fragment_4", 560, 1330, -104, spin, 2.1, 1120, 0.4, 5, 0.75);
            Orbit("FILM_C4_Fragment_2", 560, 1330, -176, spin, 2.1, 1060, 0.34, 5, 0.75);
            Art("FILM_C6_Body", MidX, MidY, 1.002);
            for (var i = 0; i < s_brakes.Length; i++)
            {
                var (x, y, x2, y2, size, cough, end) = s_brakes[i];
                Jet(t, x, y, size, -26, cough, end, i);
                Jet(t, x2, y2, size, -20, cough, end, i + 0.5);
            }
            var isFiring = t > 0.35 && t < crack;
            var turn = 12 + (reduced || !isFiring ? 0 : Sin(t * 90) * 0.35);
            Art("FILM_C6_Nozzle", 960, 622, 0.56, turn: turn, pivotX: 390.0 / 1254, pivotY: 1130.0 / 1254);
            if (isFiring)
            {
                var length = (1.75 - 0.5 * Range(t, 3.8, crack)) * EaseOut(Unit((t - 0.35) / 0.25));
                var alpha = t <= 3.8 || (t - 3.8) * 5 % 1 < 0.55 ? 1 : 0;
                MainJet(t, turn, 1106, 300, -16, length, alpha);
                MainJet(t, turn, 1078, 785, -8, length, alpha);
            }
            var age = t - crack;
            if (age > 0)
            {
                var beat = (int)(age * 9);
                var (x, y) = NozzlePoint(660, 985, turn);
                if (age < 1.25 && Noise(beat, 7) > 0.22 + age * 0.35)
                {
                    Glow(x, y, 330, 0xFF8C28, 0.5);
                    Art(s_sparks[Min(2, (int)(age * 2.2))], x, y, 1.15, turn: 6 + 20 * Noise(beat),
                        blend: Blend.Add, pivotX: 0.05, pivotY: 0.22);
                }
                (x, y) = NozzlePoint(1120 + age * 60, 330 - age * 80, turn);
                Art(Smoke, x, y, 1.5, alpha: 0.75 * (1 - Range(age, 0.6, 1.7)), blend: Blend.Add, pivotX: 0, pivotY: 1);
            }
            Fade(Dark, 1 - Range(t, 0, 0.25));
            Fade(Dark, 0.35 * Range(t, 4.9, 5.5) + 0.65 * Range(t, 5.6, 6));
        }

        private void Adrift(double t, bool reduced)
        {
            var v = Smooth(t / 4);
            SetCamera(Lerp(896, MidX, v), Lerp(436, MidY, v), Lerp(3.6, 1.03, Pow(v, 0.8)));
            Art("FILM_C7_Background", MidX, MidY, 1.03);
            Mist(300 + 26 * t, 620, 1300, 260, 0.2);
            Mist(1300 - 20 * t, 540, 1500, 240, 0.18);
            Mist(900 + 34 * t, 780, 1900, 300, 0.26);
            Glow(896, 436, 64, 0xFFBA5A, 0.7 + 0.1 * Sin(t * 2.1));
            var spin = reduced ? 0 : 40 * t;
            Art(Station, 896, 436, 0.05, turn: spin);
            Art(Station, 896, 436, 0.05, turn: spin, alpha: 0.9, blend: Blend.Add);
            foreach (var (id, x, y, size, turn, depth) in s_nearRocks)
            {
                var distance = Pow(Lerp(1.9, 1, v), depth);
                Art(s_rocks[id - 1], 896 + (x - 896) * distance, 436 + (y - 436) * distance, size, turn: turn + (reduced ? 0 : 4 * t));
            }
            Fade(Dark, 1 - Range(t, 0, 0.35));
            Fade(0, Smooth(Range(t, 2.5, 3.9)));
        }

        private void Wake(double t, bool reduced)
        {
            var reveal = Smooth(Range(t, 0.2, 3));
            SetCamera(Lerp(500, MidX, reveal), Lerp(560, MidY, reveal), Lerp(1.75, 1.04, reveal), Lerp(-1.4, 0, reveal));
            var spin = reduced ? 0 : 13 * t;
            Art("FILM_C6_Stars", 980, 900, 1.15, turn: spin);
            Orbit(s_rocks[4], 980, 900, -150, spin, 2.2, 700, 0.5, 4, 0.9);
            Orbit(s_rocks[7], 980, 900, -112, spin, 2.2, 640, 0.5, 4, 0.9);
            Art("FILM_C8_Room", MidX, MidY);
            Glow(1640, 410, 620, 0xFF3232, 0.42 * (0.5 + 0.5 * Sin(t * 3.4 - 1.2)));
            Mist(380 + 30 * t, 700, 1000, 210, 0.42);
            var stand = Smooth(Range(t, 0.7, 2.6));
            var step = reduced ? 0 : Sin(Unit((t - 0.7) / 1.9) * PI * 2) * 6;
            Art("FILM_C8_Person", Lerp(780, 838, stand) + step, 802, Lerp(0.7, 0.6, stand), Lerp(0.46, 0.6, stand),
                Lerp(-13, 0, stand) + 0.6 * Sin(t * 1.6), Range(t, 0.45, 0.8), pivotY: 1);
            Mist(460 + 46 * t, 800, 1100, 240, 0.62 * (1 - 0.5 * Range(t, 2, 4.5)), 2);
            Mist(900 - 30 * t, 850, 1300, 200, 0.5);
            Mist(420, 560 - 20 * t, 620, 260, 0.4 * (1 - Range(t, 0.6, 3)), -14);
            Fade(0, 1 - Smooth(Range(t, 0, 0.7)));
            Fade(0, Range(t, 4.2, 4.5));
        }

        private void Jet(double t, double x, double y, double size, double turn, double cough, double end, double index)
        {
            var start = 0.25 + index * 0.12;
            if (t < start || t > end + 0.9)
            {
                return;
            }
            var scale = size * EaseOut(Unit((t - start) / 0.2));
            if (t < cough)
            {
                Art(s_jets[(int)(t * 14 + index) % 3], x, y, scale * (0.92 + 0.1 * Sin(t * 43 + index)), scale,
                    turn, blend: Blend.Add, pivotX: 0.02);
            }
            else if (t < end)
            {
                var beat = (t - cough) / (end - cough) * 3;
                if (beat % 1 < 0.42)
                {
                    Art(s_puffs[Min(2, (int)beat)], x, y, scale * (1.9 - 0.4 * (int)beat) * (1 - 0.5 * (beat % 1)),
                        turn: turn, blend: Blend.Add, pivotX: 0.02);
                }
            }
            else
            {
                var age = t - end;
                Art(Smoke, x + 40 * age, y - 60 * age, size * 0.9, alpha: 0.8 * (1 - age / 0.9),
                    blend: Blend.Add, pivotX: 0, pivotY: 1);
            }
        }

        private void MainJet(double t, double turn, int x, int y, double angle, double length, double alpha)
        {
            var (mouthX, mouthY) = NozzlePoint(x, y, turn);
            Art(s_jets[(int)(t * 15 + x) % 3], mouthX, mouthY, length, 1.9, angle, alpha, Blend.Add, 0.03);
        }

        private static (double X, double Y) NozzlePoint(double x, double y, double turn)
        {
            var angle = Radians(turn);
            var u = (x - 390) * 0.56;
            var v = (y - 1130) * 0.56;
            return (960 + u * Cos(angle) - v * Sin(angle), 622 + u * Sin(angle) + v * Cos(angle));
        }

        private void Orbit(string art, double x, double y, double angle, double spin, double rate,
            double distance, double scale, double turnRate, double alpha)
        {
            var q = Radians(angle + spin * rate);
            Art(art, x + Cos(q) * distance, y + Sin(q) * distance, scale, turn: angle + spin * turnRate, alpha: alpha);
        }

        private void DrawDebris(int start, int end, double t)
        {
            for (var i = start; i < end; i++)
            {
                var (id, x, y, vx, vy, size, spin) = s_debris[i];
                Art(s_rocks[id - 1], x + vx * t, y + vy * t, size, turn: spin * t + id * 40);
            }
        }

        private void Shockwave(double age, double size, double alpha)
        {
            if (age > 0)
            {
                var spread = EaseOut(Unit(age / 3.4)) * size;
                Art("FILM_C4_Ring", 869, 425, 1.05 * spread, 0.63 * spread, -13,
                    alpha * (1 - 0.6 * Range(age, 3, 5.8)), Blend.Add);
            }
        }

        private void Blast(double x, double y, double size, double turn, double alpha)
        {
            Art(Fire, x, y, size, turn: turn, alpha: alpha, blend: Blend.Add, pivotX: 0.49, pivotY: 0.473);
        }

        private void SetCamera(double x, double y, double zoom, double turn = 0)
        {
            Camera = (x, y, zoom, turn);
        }

        private void Art(string id, double x, double y, double scale = 1, double? scaleY = null, double turn = 0,
            double alpha = 1, Blend blend = Blend.Over, double pivotX = 0.5, double pivotY = 0.5, bool sized = false)
        {
            Add(new Layer { Art = id, Kind = Shape.Sprite, Blending = blend, X = x, Y = y, Width = scale,
                Height = scaleY ?? scale, Turn = turn, Alpha = alpha, PivotX = pivotX, PivotY = pivotY, IsSized = sized, Color = 0xFFFFFF });
        }

        private void Mist(double x, double y, double width, double height, double alpha, double turn = 0)
        {
            Art(Fog, x, y, width, height, turn, alpha, sized: true);
        }

        private void Box(double x, double y, double width, double height, int color, double alpha)
        {
            Add(new Layer { Kind = Shape.Rect, X = x, Y = y, Width = width, Height = height,
                Color = color, Alpha = alpha, PivotX = 0.5, PivotY = 0.5 });
        }

        private void Glow(double x, double y, double radius, int color, double alpha, Blend blend = Blend.Add, double edge = 0)
        {
            Add(new Layer { Kind = Shape.Radial, Blending = blend, X = x, Y = y, Width = 2 * radius, Height = 2 * radius,
                Color = color, Alpha = alpha, PivotX = 0.5, PivotY = 0.5, Edge = edge });
        }

        private void Streak(double x, double y, double angle, double length, double width, int color, double alpha)
        {
            Add(new Layer { Kind = Shape.Trail, Blending = Blend.Add, X = x, Y = y, Width = length, Height = width,
                Turn = angle * 180 / PI, Color = color, Alpha = alpha, PivotX = 1, PivotY = 0.5 });
        }

        private void Fade(int color, double alpha)
        {
            Add(new Layer { Kind = Shape.Rect, IsScreen = true, Color = color, Alpha = alpha });
        }

        private void Add(Layer layer)
        {
            if (layer.Alpha > 0 && (layer.IsScreen || layer.Width > 0 && layer.Height > 0))
            {
                layer.IsGlass = _isGlass;
                _layers.Add(layer);
            }
        }

        internal static double PodX(double x) => Width * 0.2 + x * 0.8;
        private static double Unit(double x) => Clamp(x, 0, 1);
        private static double Range(double t, double a, double b) => Unit((t - a) / (b - a));
        private static double Smooth(double v) => v * v * (3 - 2 * v);
        private static double EaseOut(double v) => 1 - Pow(1 - v, 3);
        private static double Lerp(double a, double b, double v) => a + (b - a) * v;
        private static double Radians(double degrees) => degrees * PI / 180;
        private static double Noise(int i, int channel = 0)
        {
            var sample = Sin(i * 127.1 + channel * 311.7) * 43758.5453;
            return sample - Floor(sample);
        }
    }
}
