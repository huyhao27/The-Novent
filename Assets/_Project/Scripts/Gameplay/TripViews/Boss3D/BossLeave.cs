using System;
using static Novent.Gameplay.TripViews.BossShape;
using static Novent.Gameplay.TripViews.BossShape2;
using Table = Novent.Gameplay.TripViews.BossMotion2Tables;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The body sliding off the pillar as one line: the coil it had, the leap over the top, then the line it lands
    /// in. The head leads and the tail leaves later, so it shortens by itself. A port of createRoiTo in web 164
    /// trum-3d/dong-tac-2.mjs; every point is from the pillar.
    /// </summary>
    public sealed class BossLeave
    {
        private const double Landed = Math.PI * 1.5; // facing the door, -x
        private const int Between = 31;

        private static readonly double[] s_touch = { 1.3, 1.34, 1.38 }; // C1, C2, C3 leave order below

        private readonly Posed _posed = new();
        private readonly Shape _landing = new();
        private readonly P4[] _coil = new P4[BodyRings];
        private readonly P4[] _points, _ups;
        private readonly double[] _along;
        private readonly P4 _mouth0, _neck0;
        private readonly double _heading0, _nod0, _jaw0, _headStart, _length, _tailLength;
        private readonly P4[] _arm = new P4[Joints];

        public readonly BossPose2 Pose = new();

        /// <param name="coil">Body rings and mouth as phase 1 last drew them, and where its mouth looked.</param>
        public BossLeave(P4[] coil, P4 mouth, double heading, double nod, double jaw)
        {
            Array.Copy(coil, _coil, BodyRings);
            _mouth0 = mouth;
            _heading0 = heading;
            _nod0 = nod;
            _jaw0 = jaw;

            var torso = new Torso { Co = 1, Ha = 0.37, Thang = 0.3, Dau = -10, Phong = 1 };
            BossShape2.Pose(torso, 0, new double[4], _posed);
            var arms = new[] { new P4[Joints], new P4[Joints], new P4[Joints] };
            for (var t = 0; t < Claws; t++)
            {
                Arm(t, _posed.Shoulder[t], InBody(Table.Rest[t]), Arms[t].Aim, arms[t]);
            }
            _landing.Build(_posed, arms, Landed, -Table.LeaveAway, 0, 1, null, 0);

            _neck0 = _coil[BodyRings - 1];
            var first = _landing.Body[0];
            var third = _landing.Body[2];
            var ahead = new P4(Math.Cos(heading) * Math.Cos(nod), Math.Sin(nod), Math.Sin(heading) * Math.Cos(nod));
            var into = Unit(Xyz(first - third));
            var marks = new[]
            {
                Xyz(_neck0),
                Xyz(_neck0) + ahead * 1.1 + new P4(0, 1.3, 0),
                new P4((_neck0.X + first.X) / 2 + 0.9, Table.LeaveTop + 0.5, (_neck0.Z + first.Z) / 2 + 0.9),
                Xyz(first) + new P4(into.X * 1.2 + 0.4, 0.7, into.Z * 1.2 + 0.3),
                Xyz(first)
            };
            var count = BodyRings + Between + BodyRings;
            _points = new P4[count];
            _ups = new P4[count];
            var up = new P4(0, 1, 0);
            for (var i = 0; i < BodyRings; i++)
            {
                _points[i] = _coil[i];
                _ups[i] = up;
                _points[BodyRings + Between + i] = _landing.Body[i];
                _ups[BodyRings + Between + i] = _landing.Back[i];
            }
            for (var i = 0; i < Between; i++)
            {
                var q = (i / 32.0 + 1 / 32.0) * 4;
                var k = Math.Min(3, (int)Math.Floor(q));
                var f = q - k;
                var a = k > 0 ? marks[k - 1] : marks[0] * 2 - marks[1];
                var b = marks[k];
                var c = marks[k + 1];
                var d = k + 2 <= 4 ? marks[k + 2] : marks[4] * 2 - marks[3];
                _points[BodyRings + i] = (b * 2 + (c - a) * f + (a * 2 - b * 5 + c * 4 - d) * (f * f) + (b * 3 - a - c * 3 + d) * (f * f * f)) * 0.5;
                _ups[BodyRings + i] = Tron(up, _landing.Back[0], (i + 1) / 32.0);
            }
            _along = new double[count];
            for (var i = 1; i < count; i++)
            {
                _along[i] = _along[i - 1] + Len3(_points[i] - _points[i - 1]);
            }
            _headStart = _along[BodyRings - 1];
            _length = _along[count - 1];
            _tailLength = _length - _along[count - BodyRings];
        }

        private static P4 Xyz(P4 p) => new(p.X, p.Y, p.Z);

        // (ahead, aside, height) into body axes.
        private static P4 InBody(P4 l) => new(l.Y, l.Z, -l.X);

        private void Along(double s, out P4 at, out P4 up)
        {
            var a = 0;
            var b = _along.Length - 1;
            while (b - a > 1)
            {
                var c = (a + b) >> 1;
                if (_along[c] <= s)
                {
                    a = c;
                }
                else
                {
                    b = c;
                }
            }
            var f = Kep((s - _along[a]) / Math.Max(1e-6, _along[b] - _along[a]));
            at = Tron(Xyz(_points[a]), Xyz(_points[b]), f);
            up = Tron(_ups[a], _ups[b], f);
        }

        /// <param name="t">Seconds since the last anchor broke, from LeaveOff to LeaveLand.</param>
        public BossPose2 At(double t)
        {
            var head = _headStart + BossMotion.Follow(Table.LeaveHead, t).X * (_length - _headStart);
            var tail = BossMotion.Follow(Table.LeaveTail, t).X * (_length - _tailLength);
            var k = Mem((t - 1.15) / 0.33);
            // Drawn thin while leaping the pillar, swelling as it lands.
            var puff = (1 + (Table.LeavePuff - 1) * Mem((t - 1.36) / 0.14)) * (1 - 0.32 * Math.Sin(Math.PI * Kep((t - 0.8) / 0.62)));
            var shape = Pose.Shape;
            for (var i = 0; i < BodyRings; i++)
            {
                Along(tail + (head - tail) * BodyPlaces[i], out var p, out var up);
                p.W = Math.Max(0.01, (_coil[i].W + (_landing.Body[i].W - _coil[i].W) * k) * puff);
                shape.Body[i] = p;
                shape.Back[i] = up;
            }
            Along(head, out var d1, out _);
            Along(head - 1.1, out var d2, out _);
            var h = Unit(d1 - d2);
            var turned = Mem((t - Table.LeaveOff) / 0.15);
            var flat = Math.Sqrt(h.X * h.X + h.Z * h.Z);
            var path = flat > 0.2 ? Math.Atan2(h.Z, h.X) : Math.PI;
            var landed = Mem((t - 1.36) / 0.14);
            var toDoor = path + Goc(Math.PI - path) * landed;
            var nod = (_nod0 + (Math.Atan2(h.Y, flat) - _nod0) * turned) * (1 - landed) + _landing.Tilt * landed;

            var six = (int)Math.Floor(BodyRings * 0.6 + 0.5);
            var off = shape.Body[six] - _landing.Body[six];
            var c = Math.Cos(Landed);
            var s = Math.Sin(Landed);
            var shift = new P4(off.X * c + off.Z * s, off.Y, off.Z * c - off.X * s);
            for (var claw = 0; claw < Claws; claw++)
            {
                // The claws burst from the chest and touch down C2, C1, C3.
                var order = claw == 1 ? 0 : claw == 0 ? 1 : 2;
                var from = _posed.Shoulder[claw] + shift;
                var burst = from + new P4(claw == 0 ? 1.9 : -1.9, 0.2 + 0.6 * Math.Sin(Math.PI * Kep((t - 1.12) / 0.2)), -1.3);
                var tip = Tron(burst, InBody(Table.Rest[claw]), Mem((t - s_touch[order] + 0.13) / 0.13));
                Arm(claw, from, tip, Arms[claw].Aim, _arm);
                for (var i = 0; i < Joints; i++)
                {
                    var q = _arm[i];
                    shape.Arms[claw][i] = new P4(q.X * c - q.Z * s - Table.LeaveAway, q.Y, q.X * s + q.Z * c, q.W);
                }
            }
            shape.Head = d1 + (_mouth0 - Xyz(_neck0)) * (1 - turned) + h * (0.45 * turned * (1 - landed));
            shape.Length = head - tail;
            shape.Puff = 1;
            shape.Tilt = nod;
            Pose.Mat = _heading0 + Goc(toDoor - _heading0) * turned;
            Pose.Ham = _jaw0 + (1.1 - _jaw0) * Mem((t - Table.LeaveOff) / 0.25);
            Pose.IsArmoured = t < Table.DropArmour;
            Pose.Xoe = 0.3 * Mem((t - 0.8) / 0.2);
            Pose.Grown = Mem((t - Table.GrowFrom) / (Table.GrowTo - Table.GrowFrom));
            Pose.GatherFrom = 0.86 - 0.06 * k;
            Pose.GatherBack = 0.6 - 0.36 * k;
            return Pose;
        }
    }
}
