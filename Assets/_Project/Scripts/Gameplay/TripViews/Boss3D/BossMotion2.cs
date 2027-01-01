using System;
using static Novent.Gameplay.TripViews.BossShape;
using static Novent.Gameplay.TripViews.BossShape2;
using Table = Novent.Gameplay.TripViews.BossMotion2Tables;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the rules show of phase 2 Scrapmaw in one frame.</summary>
    public struct BossMotion2Input
    {
        public double X, Z, PlayerX, PlayerZ, Time, Dt;

        public double FaceDeg;

        /// <summary>HP of the body, null when there is none to read.</summary>
        public double? BodyHp;

        public bool IsExposed;

        /// <summary>Seconds the core stays open.</summary>
        public double ExposedTime;

        public int Cracks;

        public bool HasCore;

        public double CoreX, CoreZ;

        /// <summary>-1 none, else the table order of BossMotion2Tables.</summary>
        public int Attack;

        /// <summary>0 warning, 1 active, 2 recover.</summary>
        public int Part;

        /// <summary>Seconds into the part, seconds of the warning, heading deg.</summary>
        public double T, Telegraph, DirDeg;

        /// <summary>Where it just rammed the wall, known on the frame the core opens.</summary>
        public bool HasRam;

        public double RamX, RamZ;

        /// <summary>u from (X, Z) to the wall along a heading in rad.</summary>
        public Func<double, double> Wall;

        public bool IsReduced;

        /// <summary>Seconds since the last anchor broke while it is still leaving the nest.</summary>
        public double? Leaving;

        /// <summary>The core broke; stays true for the corpse.</summary>
        public bool IsDead;

        public (double X, double Z)? DeathLanding;
        public bool IsCorpseMirrored, IsCorpseSettled, IsDeathFilmed, IsCameraApproaching;
    }

    /// <summary>One frame of phase 2: the rings, web axes around (X, Z), and what the head, shell and core do.</summary>
    public sealed class BossPose2
    {
        public readonly Shape Shape = new();

        /// <summary>Heading of the mouth, jaw opening, tooth flare rad, shell opening.</summary>
        public double Mat, Ham, Xoe, Vo;

        /// <summary>Seconds of breathing, null holds the breath.</summary>
        public double? Tho;

        public int Cracks;

        /// <summary>Glow of the core 0 to 1, white flash of the core.</summary>
        public double CoreGlow, Flash;

        /// <summary>How far spikes, shell and claws have grown out, 1 once loose.</summary>
        public double Grown = 1;

        /// <summary>Still wearing the plates of phase 1.</summary>
        public bool IsArmoured;

        /// <summary>The neck gathers behind the mouth from this place, stopping this far behind it.</summary>
        public double GatherFrom = 0.8, GatherBack = 0.2 * NO;

        /// <summary>Dying: how far the shell doors have flown, how dull the hide has turned, where they fly to.</summary>
        public double WingsOff, Pale;

        public readonly P4[] Wings = new P4[2];
    }

    /// <summary>
    /// Phase 2 motion, a port of createDongTac2 in web 164 trum-3d/dong-tac-2.mjs. Picture only: it reads the
    /// attack and never writes back. Allocates only when an event starts.
    /// </summary>
    public sealed class BossMotion2
    {
        private const double CameraHeading = -135 * Rad;
        private const double FullTurn = 2 * Math.PI;

        private enum Gait { Planted, Walking, Held }

        private sealed class Claw
        {
            public P4 At, From, To, Aim;
            public Gait Kind;
            public double T, Long, High;
            public bool IsPivot, IsSitting, IsBracing, IsOnWall;
        }

        private enum Order { Walk, Pin, Hold, Reach, Own }

        private struct Command
        {
            public Order Kind;
            public P4 To; // Hold: body (ahead, aside, height); Reach: world
            public double Tau, Long;
            public bool IsPivot, IsSitting;
        }

        private struct Sit
        {
            public double X, Z, G0, G, At;
        }

        private struct Shut
        {
            public double At, Mo, Vo;
            public bool IsCracked;
        }

        public readonly BossPose2 Pose = new();

        private readonly double[] _p = (double[])Table.Yen.Clone();
        private readonly double[] _goal = new double[Table.Count];
        private readonly double[] _tail = new double[4];
        private readonly Claw[] _claws = new Claw[Claws];
        private readonly Command[] _orders = new Command[Claws];
        private readonly int[] _walkers = new int[Claws];
        private readonly Posed _posed = new();
        private readonly P4[][] _arms = { new P4[Joints], new P4[Joints], new P4[Joints] };
        private readonly P4[] _stab = new P4[Joints];
        private double _mo, _vo;
        private double? _heading;
        private bool _hasLast;
        private double _lastX, _lastZ, _speedX, _speedZ, _spin;
        private Sit? _sit;
        private Shut? _shut;
        private double _beat;
        private int _lastCracks;
        private double? _lastHp;
        private double _flashAt = -9, _jolt;
        private int _lastPart = -1;
        private double? _brakeAt;
        private bool _isLongBrake;
        private (double At, double Mo, double Vo, double X, double Z)? _death;
        private double _moveX, _moveZ;
        private double _deathHeld, _deathStepShare;

        public double Heading => _heading ?? 0;

        /// <summary>Where a claw tip is planted or passing, world axes: game x, height, game z.</summary>
        public P4 ClawAt(int claw) => _claws[claw]?.At ?? default;

        public double Opening => _mo;

        /// <summary>A body number of the last frame, by BossMotion2Tables index.</summary>
        public double Number(int what) => _p[what];

        /// <summary>Seconds of the motion table that match the running attack (gioBang2).</summary>
        public static double TableSeconds(int attack, int part, double t, double telegraph)
        {
            var bao = Table.Bao[attack];
            var cuoi = Table.Cuoi[attack];
            if (part != 0)
            {
                return bao + (part == 2 ? Table.Danh[attack] : 0) + t;
            }
            return t < telegraph - cuoi ? (t * (bao - cuoi)) / Math.Max(0.01, telegraph - cuoi) : bao - (telegraph - t);
        }

        private static double Value(BossMotionTables.Key[] keys, double t) => BossMotion.Follow(keys, t).X;

        private static P4 ToWorld(P4 l, double x, double z, double g)
        {
            var c = Math.Cos(g);
            var s = Math.Sin(g);
            return new P4(x + l.X * c - l.Z * s, l.Y, z + l.X * s + l.Z * c);
        }

        private static P4 ToBody(P4 w, double x, double z, double g)
        {
            var c = Math.Cos(g);
            var s = Math.Sin(g);
            var dx = w.X - x;
            var dz = w.Z - z;
            return new P4(dx * c + dz * s, w.Y, dz * c - dx * s);
        }

        // (ahead, aside, height) into body axes (vaoThan).
        private static P4 InBody(P4 l) => new(l.Y, l.Z, -l.X);

        // u to the face of the room core along (c, s), infinity when clear.
        private static double ToPillar(in BossMotion2Input b, double c, double s)
        {
            if (!b.HasCore)
            {
                return double.PositiveInfinity;
            }
            var x = b.CoreX - b.X;
            var z = b.CoreZ - b.Z;
            var ahead = x * c + z * s;
            return ahead > 0 && Math.Abs(x * s - z * c) < 1.6 ? ahead - 1 : double.PositiveInfinity;
        }

        public BossPose2 Step(in BossMotion2Input input)
        {
            var time = input.Time;
            var dt = input.Dt;
            var muc = input.IsReduced ? 0.0 : 1.0;
            var bx = input.X;
            var bz = input.Z;
            var face = input.FaceDeg * Rad;
            if (_hasLast && Math.Sqrt((bx - _lastX) * (bx - _lastX) + (bz - _lastZ) * (bz - _lastZ)) > 2)
            {
                _hasLast = false;
                _speedX = _speedZ = 0;
            }
            if (_hasLast && dt > 1e-6)
            {
                var k = 1 - Math.Exp(-dt / 0.05);
                _speedX += ((bx - _lastX) / dt - _speedX) * k;
                _speedZ += ((bz - _lastZ) / dt - _speedZ) * k;
            }
            if (dt > 1e-6 || !_hasLast)
            {
                _lastX = bx;
                _lastZ = bz;
                _hasLast = true;
            }

            // Event marks.
            var attack = input.IsDead ? -1 : input.Attack;
            var part = input.Part;
            var isAttacking = attack >= 0;
            if (input.BodyHp.HasValue && _lastHp.HasValue && input.BodyHp.Value < _lastHp.Value - 1e-9 && time - _flashAt > 0.33)
            {
                _jolt = time - _flashAt < 1 ? _jolt * 0.6 : 1;
                _flashAt = time;
            }
            if (input.BodyHp.HasValue)
            {
                _lastHp = input.BodyHp;
            }
            if (input.IsDead && !_death.HasValue)
            {
                _death = (input.IsCorpseSettled ? time - Table.DeathEnd : time, _mo, _vo, _moveX, _moveZ);
                if (input.IsDeathFilmed && !input.IsReduced && input.DeathLanding is { } landing)
                {
                    var dx = landing.X - bx - _moveX;
                    var dz = landing.Z - bz - _moveZ;
                    var distance = Math.Sqrt(dx * dx + dz * dz);
                    if (distance > Table.DeathStepNear)
                    {
                        _deathStepShare = 1 - Table.DeathStepNear / distance;
                    }
                }
                _sit = null;
                _shut = null;
                _brakeAt = null;
            }
            if (input.IsExposed && !input.IsDead && !_sit.HasValue)
            {
                var g0 = _heading ?? face;
                _sit = new Sit { X = bx, Z = bz, G0 = g0, G = input.HasRam ? Math.Atan2(input.RamZ - bz, input.RamX - bx) : g0, At = time };
                _shut = null;
                _brakeAt = null;
            }
            if (!input.IsExposed && _sit.HasValue)
            {
                _shut = new Shut { At = time, Mo = _mo, Vo = _vo, IsCracked = input.Cracks > _lastCracks };
                _sit = null;
            }
            _lastCracks = input.Cracks;
            if (_shut.HasValue && time - _shut.Value.At > 0.6)
            {
                _shut = null;
            }
            // A ram into the wall that catches the player brakes the same way.
            if (isAttacking && Table.IsCharge(attack) && _lastPart == 1 && part == 2)
            {
                _brakeAt = time;
                _isLongBrake = attack != Table.ChargeLong;
                foreach (var claw in _claws)
                {
                    if (claw != null)
                    {
                        claw.IsBracing = false;
                    }
                }
            }
            if (_brakeAt.HasValue && time - _brakeAt.Value > (_isLongBrake ? 1 : 0.7))
            {
                _brakeAt = null;
            }
            if (isAttacking && part == 0 && _lastPart != 0)
            {
                _brakeAt = null;
            }
            _lastPart = isAttacking ? part : -1;

            // Body numbers.
            var tb = isAttacking ? TableSeconds(attack, part, input.T, input.Telegraph) : 0;
            Array.Copy(Table.Yen, _goal, Table.Count);
            var tau = 0.07;
            double spinTurn = 0;
            var mo = _mo;
            var vo = _vo;
            var gGoal = face;
            double? look = null; // null looks along the body
            double moveX = 0, moveZ = 0;
            double? whip = null;
            var isCharging = isAttacking && part == 1 && Table.IsCharge(attack);
            var dir = input.DirDeg * Rad;
            var roi = input.Leaving;
            if (roi.HasValue)
            {
                foreach (var track in Table.Roar)
                {
                    _goal[track.What] = Value(track.Keys, roi.Value);
                }
                tau = 0.03;
            }
            else if (isCharging)
            {
                foreach (var (what, value) in Table.Lao[attack])
                {
                    _goal[what] = value;
                }
                // About to ram: the picture creeps forward so the forehead just meets the wall.
                if (attack == Table.ChargeWall)
                {
                    _goal[Table.Toi] = Math.Min(input.Wall(dir), ToPillar(input, Math.Cos(dir), Math.Sin(dir))) < 4.5 ? -0.45 : -0.6;
                }
                tau = 0.05;
                gGoal = dir;
            }
            else if (isAttacking)
            {
                gGoal = dir;
                if (part == 0 || !Table.IsCharge(attack))
                {
                    foreach (var track in Table.Than[attack])
                    {
                        if (track.What == Table.Xoay)
                        {
                            spinTurn = Value(track.Keys, tb) * Rad;
                        }
                        else
                        {
                            _goal[track.What] = Value(track.Keys, tb);
                        }
                    }
                }
                tau = tb < 0.25 ? 0.1 : tb > Table.Bao[attack] - 0.12 && tb < Table.Bao[attack] + 0.4 ? 0.03 : 0.05;
            }
            if (_brakeAt.HasValue)
            {
                var h = time - _brakeAt.Value;
                foreach (var track in Table.Brake)
                {
                    _goal[track.What] = Value(track.Keys, h);
                }
                if (_isLongBrake && h > 0.3)
                {
                    _goal[Table.Van] = muc * Table.BrakeShake * Math.Sin((h - 0.3) * 14) * (1 - Mem((h - 0.6) / 0.4));
                }
                if (h > 0.2)
                {
                    gGoal = Math.Atan2(input.PlayerZ - bz, input.PlayerX - bx);
                }
                tau = 0.03;
            }
            if (_sit.HasValue)
            {
                var lo = _sit.Value;
                var h = time - lo.At;
                var con = input.ExposedTime;
                var wake = Mem((Table.LoTinh - con) / 0.35);
                var m1 = h < Table.LoKhung ? 0
                    : h < Table.LoNgoi ? Table.LoQua * Mem((h - Table.LoKhung) / (Table.LoNgoi - Table.LoKhung))
                    : Table.LoQua + (1 - Table.LoQua) * Mem((h - Table.LoNgoi) / (Table.LoHet - Table.LoNgoi));
                mo = m1 * (1 - wake);
                vo = Mem((h - Table.LoVoTu) / (Table.LoVoToi - Table.LoVoTu)) * (1 - 0.5 * Mem((Table.LoTinh - con) / Table.LoTinh))
                    + (con < Table.LoTinh ? 0.04 * muc * Math.Sin(time * 60) : 0);
                var chest = CameraHeading + Kep(Goc(lo.G - CameraHeading), -Table.LoNgucCam * Rad, Table.LoNgucCam * Rad);
                var bendBy = Goc(lo.G - lo.G0);
                var gRam = lo.G0 + bendBy * Mem(h / 0.16); // the head turns at once, hips and tail follow
                whip = (bendBy / Rad) * Math.Min(1, h / 0.04) * (1 - Mem(h / 0.16));
                _heading = gRam + Goc(chest - lo.G) * Mem((h - Table.LoKhung) / 0.27);
                gGoal = _heading.Value;
                var back = 1 - Mem((h - 0.05) / 0.29); // the rules bounce at once, the picture stays on the wall a beat
                moveX = (lo.X - bx) * back;
                moveZ = (lo.Z - bz) * back;
                _goal[Table.Co] = Value(s_sitCo, h);
                _goal[Table.Toi] = Value(s_sitToi, h);
                _goal[Table.Thang] = Value(s_sitThang, h);
                _goal[Table.Nang] = Value(s_sitNang, h);
                _goal[Table.Ha] = 0.12 * (1 - mo) - Table.LoCao * Math.Sin(Math.PI * Kep((h - Table.LoKhung) / 0.26));
                _goal[Table.Dau] = Value(s_sitDau, h);
                _goal[Table.Ham] = Value(s_sitHam, h);
                _goal[Table.Rang] = Value(s_sitRang, h);
                var dizzy = muc * Mem((h - 0.55) / 0.3) * (1 - wake);
                var a = (time * Math.PI * 2) / Table.LoDaoNhip;
                _goal[Table.Lan] = Table.LoDaoDo * dizzy * Math.Sin(a);
                _goal[Table.Ngua] = Table.LoDaoDo * dizzy * Math.Cos(a);
                _goal[Table.Dau] += Table.LoDaoDau * 0.5 * dizzy * Math.Sin(a / 2 + 0.8);
                look = _heading.Value + Table.LoDaoDau * Rad * dizzy * Math.Sin(a - 0.9);
                tau = 0.02;
            }
            else if (_shut.HasValue)
            {
                var khep = _shut.Value;
                var h = time - khep.At;
                mo = khep.Mo * (1 - Mem(h / Table.KhepSap));
                vo = khep.Vo * (1 - Mem((h - Table.KhepVoTu) / (Table.KhepVoToi - Table.KhepVoTu)));
                if (khep.IsCracked && h < 0.35)
                {
                    _goal[Table.Ham] = Value(Table.KhepHam, h);
                    _goal[Table.Ngua] += Value(Table.KhepNgua, h);
                }
            }
            else if (!_death.HasValue)
            {
                mo = _mo * Math.Exp(-dt / 0.08);
                vo = _vo * Math.Exp(-dt / 0.05);
            }
            double dyingFor = 0;
            var deathStep = 0.0;
            var corpseSide = input.IsCorpseMirrored ? -1 : 1;
            var corpseX = (input.DeathLanding?.X ?? bx) - bx;
            var corpseZ = (input.DeathLanding?.Z ?? bz) - bz;
            if (_death is { } death)
            {
                var age = time - death.At - _deathHeld;
                var excess = Math.Max(0, age - Table.DeathHoldAt);
                if (input.IsDeathFilmed && !input.IsReduced)
                {
                    // P3 can take longer than the web shot due to the camera's pan and zoom limits.
                    var hold = input.IsCameraApproaching ? excess
                        : _deathStepShare > 0 ? Math.Min(excess, Math.Max(0, Table.DeathStepSeconds - _deathHeld)) : 0;
                    _deathHeld += hold;
                    age -= hold;
                }
                dyingFor = Math.Min(Table.DeathEnd, age);
                deathStep = Kep(_deathHeld / Table.DeathStepSeconds);
                foreach (var track in Table.Death)
                {
                    _goal[track.What] = Value(track.Keys, dyingFor);
                }
                _goal[Table.Lan] += Table.DeathHoldWobble * Math.Sin(_deathHeld * FullTurn * Table.DeathHoldHz)
                    * (1 - Value(Table.DeathFall, dyingFor));
                if (_deathStepShare > 0 && deathStep < 1)
                {
                    _goal[Table.Ha] += Table.DeathStepBob * Math.Abs(Math.Sin(deathStep * FullTurn));
                }
                mo = Math.Max(death.Mo, Mem((dyingFor - 0.05) / 0.25));
                vo = Value(Table.DeathDoors, dyingFor) * Math.Max(death.Vo, Mem(dyingFor / 0.2));
                gGoal = CameraHeading; // the empty chest faces the camera
                tau = 0.03;
            }
            var isIdle = !isAttacking && !_sit.HasValue && !_brakeAt.HasValue && !roi.HasValue && !_death.HasValue;
            if (isIdle)
            {
                // Lurking: breathing, the tail drawing a figure eight, the body bobbing with the steps.
                for (var t = 0; t < Claws; t++)
                {
                    var claw = _claws[t];
                    if (claw == null || claw.Kind != Gait.Walking)
                    {
                        continue;
                    }
                    var u = Kep(claw.T / claw.Long);
                    _goal[Table.Ha] -= 0.08 * muc * Math.Sin(Math.PI * u);
                    _goal[Table.Lan] = muc * 4 * Math.Sin(Math.PI * u) * (t == 0 ? 1 : -1);
                    break;
                }
                _goal[Table.Ngang] += muc * 13 * Math.Sin((time * Math.PI * 2) / 2.4);
                _goal[Table.Nang] += muc * 6 * Math.Sin((time * Math.PI * 4) / 2.4);
                _goal[Table.Ham] = 0.95 + 0.05 * muc * Math.Sin((time * Math.PI * 2) / 1.6);
                if (input.Cracks >= 2)
                {
                    _goal[Table.Dau] -= 5;
                    _goal[Table.Ha] += 0.08;
                }
                if (input.Cracks >= 3)
                {
                    _goal[Table.Lan] -= 5;
                }
            }
            if (isCharging)
            {
                _goal[Table.Ngang] += muc * 14 * Math.Sin(time * Math.PI * 8);
            }
            if (time - _flashAt < 0.25 && _sit.HasValue)
            {
                _goal[Table.Toi] -= 0.15 * _jolt * muc * (time - _flashAt < 0.05 ? (time - _flashAt) / 0.05 : 1 - (time - _flashAt - 0.05) / 0.2);
            }
            // Just landed: straight into the pose of the leaving scene.
            if (roi.HasValue && _p[Table.Phong] == 1 && roi.Value < Table.LeaveLand + 0.1)
            {
                Array.Copy(_goal, _p, Table.Count);
            }
            var blend = 1 - Math.Exp(-dt / tau);
            for (var i = 0; i < Table.Count; i++)
            {
                if (i != Table.Xoay)
                {
                    _p[i] += (_goal[i] - _p[i]) * blend;
                }
            }
            if (whip.HasValue)
            {
                _p[Table.Van] = whip.Value;
            }
            _mo = mo;
            _vo = vo;

            // Heading.
            _heading ??= gGoal;
            var heading = _heading.Value;
            var before = heading;
            if (!_sit.HasValue)
            {
                var d = Goc(gGoal - heading);
                var step = d * (1 - Math.Exp(-dt / (isAttacking ? 0.075 : 0.1)));
                var most = (isAttacking || _brakeAt.HasValue || _death.HasValue ? 720 : 240) * Rad * dt;
                heading += Kep(step, -most, most);
                _heading = heading;
            }
            if (dt > 1e-6)
            {
                _spin += (Goc(heading - before) / dt - _spin) * (1 - Math.Exp(-dt / 0.05));
            }
            var mat = heading + spinTurn;
            var g = mat + Math.PI / 2;

            // Tail: each joint follows the one before it, about 0.06 s late, and swings out when the body turns.
            var lead = _p[Table.Ngang] - (_spin / Rad) * 0.05;
            var late = attack == Table.Tail && tb > 0.9 && tb < 1.3 ? 0.015 : 0.045;
            for (var i = 3; i >= 0; i--)
            {
                _tail[i] += (lead - _tail[i]) * (1 - Math.Exp(-dt / late));
                lead = _tail[i];
            }

            var torso = new Torso
            {
                Co = _p[Table.Co], S = _p[Table.S], Ngua = _p[Table.Ngua], Dau = _p[Table.Dau], Rut = _p[Table.Rut],
                Ha = _p[Table.Ha], Toi = _p[Table.Toi], Van = _p[Table.Van], Lan = _p[Table.Lan], Ngang = _p[Table.Ngang],
                Nang = _p[Table.Nang], Thang = _p[Table.Thang], Phong = _p[Table.Phong]
            };
            BossShape2.Pose(torso, mo, _tail, _posed);
            if (_death is { } fall)
            {
                var w = Value(Table.DeathFall, dyingFor);
                var wHead = Value(Table.DeathHead, dyingFor);
                for (var i = 0; i < Marks; i++)
                {
                    var q = _posed.Body[i];
                    var to = MirrorCorpse(Table.CorpseBody[i], corpseSide);
                    to.W = q.W;
                    _posed.Body[i] = Tron(q, to, i > 6 ? wHead : w);
                }
                _posed.Head = Tron(_posed.Head, MirrorCorpse(Table.CorpseHead, corpseSide), wHead);
                _posed.Tilt += (Table.CorpseTilt * Rad - _posed.Tilt) * wHead;
                _posed.Side = Unit(Tron(_posed.Side, MirrorCorpse(Table.CorpseSide, corpseSide), w));
                for (var t = 0; t < Claws; t++)
                {
                    var shoulder = Table.CorpseShoulders[CorpseClaw(t, corpseSide)];
                    _posed.Shoulder[t] = Tron(_posed.Shoulder[t], MirrorCorpse(shoulder, corpseSide), w);
                }
                var twoSteps = deathStep < 0.5 ? Mem(deathStep * 2) / 2 : 0.5 + Mem(deathStep * 2 - 1) / 2;
                var share = w + (1 - w) * _deathStepShare * twoSteps;
                moveX = fall.X * (1 - share) + corpseX * share;
                moveZ = fall.Z * (1 - share) + corpseZ * share;
            }
            _moveX = moveX;
            _moveZ = moveZ;
            var ox = bx + moveX;
            var oz = bz + moveZ;

            // Claws.
            P4 Home(int t) => ToWorld(InBody(Table.Rest[t]), ox, oz, g);
            var v = Math.Sqrt(_speedX * _speedX + _speedZ * _speedZ);
            var ahead = v > 0.4 ? new P4(_speedX / v, 0, _speedZ / v) * Math.Min(Table.StepLead, v * 0.45) : default;
            for (var t = 0; t < Claws; t++)
            {
                _orders[t] = new Command { Kind = Order.Walk };
            }
            var isHurried = Math.Abs(_spin) > 2 || roi.HasValue;
            double? ownStab = null;
            if (_sit.HasValue)
            {
                var h = time - _sit.Value.At;
                var con = input.ExposedTime;
                for (var t = 0; t < Claws; t++)
                {
                    var sat = Base[1].Arms[t][4];
                    var twitch = t == 1 ? 0 : 0.12 * muc * Math.Pow(Math.Max(0, Math.Sin((time * Math.PI * 2) / 0.9 + (t == 0 ? 0 : 2))), 8);
                    var l = new P4(-sat.Z, sat.X, Math.Max(0.03, sat.Y) + twitch);
                    _orders[t] = h < 0.2 ? Holding(Table.Flung[t], 0.05) : Holding(l, 0.07);
                    if (t == 1 && h > Table.LoCam[1] && con > Table.LoTinh)
                    {
                        _orders[t] = _claws[t] != null && _claws[t].Kind == Gait.Planted && _claws[t].IsSitting
                            ? new Command { Kind = Order.Pin }
                            : new Command { Kind = Order.Reach, To = ToWorld(InBody(new P4(l.X, l.Y, 0.03)), ox, oz, g), Long = 0.08, IsSitting = true };
                    }
                    if (t != 1 && con < Table.LoCam[t])
                    {
                        _orders[t] = new Command { Kind = Order.Walk };
                    }
                    if (t == 1 && con <= Table.LoTinh)
                    {
                        _orders[t] = new Command { Kind = Order.Walk };
                    }
                }
            }
            else if (_brakeAt.HasValue)
            {
                var h = time - _brakeAt.Value;
                if (h < 0.3)
                {
                    for (var t = 0; t < 2; t++)
                    {
                        if (_claws[t] == null || !_claws[t].IsBracing)
                        {
                            var c = Math.Cos(heading);
                            var s = Math.Sin(heading);
                            var far = Math.Min(input.Wall(heading), ToPillar(input, c, s));
                            var l = Table.Brace[t];
                            var onWall = far < 4.2;
                            var claw = _claws[t] ??= new Claw();
                            claw.Kind = Gait.Planted;
                            claw.IsOnWall = onWall;
                            claw.IsBracing = true;
                            claw.At = onWall
                                ? new P4(bx + c * far - s * l.Y, l.Z, bz + s * far + c * l.Y)
                                : new P4(bx + c * (l.X - 0.4) - s * l.Y * 1.6, 0.03, bz + s * (l.X - 0.4) + c * l.Y * 1.6);
                        }
                        _orders[t] = new Command { Kind = Order.Pin };
                    }
                }
                else
                {
                    // C1 leaves the wall first, then C2, C3 still leaning.
                    for (var t = 0; t < 2; t++)
                    {
                        if (_claws[t] == null || !_claws[t].IsBracing)
                        {
                            continue;
                        }
                        if (h < (t == 0 ? 0.3 : 0.44))
                        {
                            _orders[t] = new Command { Kind = Order.Pin };
                        }
                        else
                        {
                            _claws[t].IsOnWall = _claws[t].IsBracing = false;
                            _orders[t] = new Command { Kind = Order.Reach, To = Home(t), Long = 0.13 };
                        }
                    }
                }
                if (h > 0.05 && h < 0.6)
                {
                    _orders[2] = new Command { Kind = Order.Pin };
                }
                if (h > 0.44 && h < 0.6 && !(_claws[0]?.IsBracing ?? false))
                {
                    _orders[0] = new Command { Kind = Order.Pin };
                }
                if (h < 0.05 && _claws[2]?.Kind != Gait.Planted)
                {
                    _orders[2] = new Command { Kind = Order.Reach, To = Home(2), Long = 0.05 };
                }
            }
            else if (isAttacking)
            {
                if (Table.IsCharge(attack))
                {
                    if (part == 0)
                    {
                        var pin = tb > Table.Bao[attack] - 0.3;
                        for (var t = 0; t < Claws; t++)
                        {
                            _orders[t] = new Command { Kind = pin ? Order.Pin : Order.Walk };
                        }
                    }
                    if (part == 1)
                    {
                        var far = Math.Min(input.Wall(dir), ToPillar(input, Math.Cos(dir), Math.Sin(dir))) - 3.5;
                        for (var t = 0; t < Claws; t++)
                        {
                            var isWall = attack == Table.ChargeWall;
                            var l = Table.Spread[t];
                            if (isWall)
                            {
                                l = Table.Squeeze[t];
                            }
                            else if (far < 1.7 && t < 2)
                            {
                                l = Table.Brace[t];
                            }
                            else if (input.T > 0.18)
                            {
                                l = new P4(l.X - 1.4, l.Y * 0.8, l.Z);
                            }
                            _orders[t] = Holding(l, isWall ? 0.04 : far < 1.7 ? 0.03 : 0.07);
                        }
                    }
                }
                else if (attack == Table.Tail)
                {
                    _orders[1] = tb < 0.3 || tb >= 1.3 ? new Command { Kind = Order.Walk }
                        : _claws[1] != null && _claws[1].IsPivot ? new Command { Kind = Order.Pin }
                        : new Command { Kind = Order.Reach, To = ToWorld(InBody(Table.Pivot), ox, oz, g), Long = 0.16, IsPivot = true };
                    if ((tb > 0.2 && tb < 0.5) || tb > 1.3)
                    {
                        _orders[0] = _orders[2] = new Command { Kind = Order.Pin };
                    }
                    if (tb > 1.3)
                    {
                        _orders[1] = new Command { Kind = Order.Pin };
                    }
                    if (tb > 1.62)
                    {
                        _orders[2] = new Command { Kind = Order.Walk };
                    }
                    if (tb > 0.6 && tb <= 0.92)
                    {
                        _orders[0] = _orders[2] = new Command { Kind = Order.Pin };
                    }
                    if (tb > 0.92 && tb < 1.42)
                    {
                        _orders[0] = Holding(Table.SweepC1, 0.03);
                    }
                    else if (tb >= 1.42 && tb < 1.6)
                    {
                        _orders[0] = new Command { Kind = Order.Walk };
                    }
                    if (tb > 0.92 && tb < 1.14)
                    {
                        _orders[2] = Holding(Table.SweepC3, 0.03);
                    }
                }
                else if (attack == Table.Stab)
                {
                    // C1 waits for the other two to finish their step before leaving the floor.
                    if (tb > 0.3)
                    {
                        ownStab = tb;
                        _orders[0] = new Command { Kind = Order.Own };
                    }
                    else
                    {
                        _orders[0] = new Command { Kind = Order.Pin };
                    }
                }
            }

            if (roi.HasValue && roi.Value > Table.LiftFrom && roi.Value < Table.LiftTo)
            {
                _orders[0] = Holding(new P4(2.4, 2.2, Table.LiftHigh), 0.05);
            }

            if (_death is { } dead)
            {
                for (var t = 0; t < Claws; t++)
                {
                    _orders[t] = Holding(DeathClawAt(t, corpseSide, dyingFor), 0.05);
                }
                if (_deathStepShare > 0 && deathStep > 0 && dyingFor <= Table.DeathHoldAt + 0.02)
                {
                    var stepping = (int)(deathStep * 2);
                    for (var t = 0; t < Table.DeathStepClaws.Length; t++)
                    {
                        var share = _deathStepShare * (t + 1) / 2;
                        var stepX = bx + dead.X * (1 - share) + corpseX * share;
                        var stepZ = bz + dead.Z * (1 - share) + corpseZ * share;
                        _orders[t] = t == stepping
                            ? new Command
                            {
                                Kind = Order.Reach, IsSitting = true, Long = Table.DeathStepSeconds * 0.42,
                                To = ToWorld(InBody(Table.DeathStepClaws[t]), stepX, stepZ, g)
                            }
                            : new Command { Kind = Order.Pin };
                    }
                }
            }

            var walking = 0;
            for (var t = 0; t < Claws; t++)
            {
                if (_claws[t]?.Kind == Gait.Walking)
                {
                    walking++;
                }
            }
            double Off(int t)
            {
                var claw = _claws[t];
                if (claw == null)
                {
                    return 0;
                }
                var home = Home(t);
                var dx = claw.At.X - home.X - ahead.X * 0.3;
                var dz = claw.At.Z - home.Z - ahead.Z * 0.3;
                return (Stretched(t) ? 1.5 : 0) + Math.Sqrt(dx * dx + dz * dz);
            }
            bool Stretched(int t) => Len3(ToBody(_claws[t].At, ox, oz, g) - _posed.Shoulder[t]) > Reach(t) * 1.04;
            // Past its reach a pinned claw lifts anyway, or the arm stretches like a stick.
            for (var t = 0; t < Claws; t++)
            {
                var claw = _claws[t];
                if (_orders[t].Kind == Order.Pin && claw != null && claw.Kind == Gait.Planted && !claw.IsBracing && !claw.IsPivot && Stretched(t))
                {
                    _orders[t] = new Command { Kind = Order.Walk };
                }
            }
            var walkers = 0;
            for (var t = 0; t < Claws; t++)
            {
                if (_orders[t].Kind != Order.Walk)
                {
                    continue;
                }
                var at = walkers++;
                while (at > 0 && Off(_walkers[at - 1]) < Off(t))
                {
                    _walkers[at] = _walkers[at - 1];
                    at--;
                }
                _walkers[at] = t;
            }
            for (var t = 0; t < Claws; t++)
            {
                var o = _claws[t] ??= new Claw { At = Home(t), Kind = Gait.Planted, Aim = Arms[t].Aim };
                if (o.Aim.X == 0 && o.Aim.Y == 0 && o.Aim.Z == 0)
                {
                    o.Aim = Arms[t].Aim;
                }
                var order = _orders[t];
                if (!order.IsPivot && order.Kind != Order.Pin)
                {
                    o.IsPivot = false;
                }
                if (!order.IsSitting && order.Kind != Order.Pin)
                {
                    o.IsSitting = false;
                }
                if (order.Kind == Order.Hold)
                {
                    o.Kind = Gait.Held;
                    var w = ToWorld(InBody(order.To), ox, oz, g);
                    o.At = Tron(o.At, w, 1 - Math.Exp(-dt / (order.Tau + (t == 2 ? 0.015 : 0))));
                }
                else if (order.Kind == Order.Reach && o.Kind != Gait.Walking
                    && !(o.Kind == Gait.Planted && ((order.IsPivot && o.IsPivot) || (order.IsSitting && o.IsSitting))))
                {
                    Lift(o, order.To, order.Long, 0.25);
                    o.IsPivot = order.IsPivot;
                    o.IsSitting = order.IsSitting;
                }
                else if (order.Kind == Order.Walk)
                {
                    var e = Off(t);
                    var lifts = (o.Kind == Gait.Held && walking < 1)
                        || (o.Kind == Gait.Planted && ((walkers > 0 && _walkers[0] == t && walking == 0 && e > Table.StepSlack)
                            || (e > Table.StepMost && walking < 2 && !isAttacking && v > 0.4)));
                    if (lifts)
                    {
                        Lift(o, Home(t), isHurried || isAttacking ? Table.StepQuick : Kep((Table.StepTime * 2.4) / Math.Max(2.4, v), 0.12, Table.StepTime),
                            isHurried ? 0.3 : Table.StepHeight);
                        walking++;
                    }
                }
                if (o.Kind == Gait.Walking)
                {
                    o.T += dt;
                    var u = Kep(o.T / o.Long);
                    if (order.Kind == Order.Walk && u < 0.7)
                    {
                        o.To = Home(t) + ahead;
                    }
                    var at = Tron(o.From, o.To, Mem(u));
                    at.Y += o.High * Math.Sin(Math.PI * u) * (1 - 0.3 * u);
                    o.At = at;
                    if (u >= 1)
                    {
                        o.Kind = Gait.Planted;
                        o.At = o.To;
                    }
                }
            }

            // Build.
            for (var t = 0; t < Claws; t++)
            {
                var o = _claws[t];
                var tip = ToBody(o.At, ox, oz, g);
                var lies = _death.HasValue && dyingFor > 0.7 ? DeathClawEnd(t, corpseSide) : (P4?)null;
                var aim = lies is { } l ? Unit(new P4(l.Y, -0.3, -l.X))
                    : o.IsOnWall ? Unit(new P4(0.05, -0.15, -1))
                    : _sit.HasValue || _death.HasValue ? Unit(Tron(Arms[t].Aim, Unit(Base[1].Arms[t][4] - Base[1].Arms[t][3]), mo))
                    : Arms[t].Aim;
                o.Aim = Unit(Tron(o.Aim, aim, 1 - Math.Exp(-dt / 0.06)));
                Arm(t, _posed.Shoulder[t], tip, o.Aim, _arms[t]);
            }
            if (ownStab.HasValue)
            {
                var tk = ownStab.Value;
                StabArm(tk, input, dir, _posed.Shoulder[0], ox, oz, g);
                var into = Mem((tk - 0.3) / 0.15) * (1 - Mem((tk - 1.8) / 0.25));
                for (var i = 0; i < Joints; i++)
                {
                    _arms[0][i] = Tron(_arms[0][i], _stab[i], into);
                }
                if (into > 0.5)
                {
                    _claws[0].Kind = Gait.Held;
                    _claws[0].At = ToWorld(_arms[0][4], ox, oz, g);
                }
            }
            if (attack == Table.Tail && tb > 0.4 && tb < 0.92)
            {
                look = mat + Kep(Goc(Math.Atan2(input.PlayerZ - bz, input.PlayerX - bx) - mat), -0.7, 0.7);
            }
            var isCracked = input.Cracks >= 2;
            var tho = input.IsReduced || _death.HasValue ? (double?)null : time;
            Pose.Shape.Build(_posed, _arms, g, moveX, moveZ, _p[Table.Phong], tho * (isCracked ? 1.4 : 1), isCracked ? 0.05 : 0.03);
            // Blinks a second, faster with every crack and at the end, never over three.
            var cracks = Math.Min(3, input.Cracks);
            var rate = Math.Min(3, (cracks == 0 ? 0.8 : cracks == 1 ? 1.4 : cracks == 2 ? 2.1 : 3) * (input.ExposedTime < 2 ? 1.5 : 1));
            _beat = (_beat + rate * dt) % 1;

            if (_death.HasValue)
            {
                var headDown = Value(Table.DeathHead, dyingFor);
                look = mat + corpseSide * Table.CorpseTurn * Rad * headDown;
                cracks = dyingFor > 0.1 ? 4 : cracks;
                Pose.WingsOff = Value(Table.DeathWings, dyingFor);
                Pose.Pale = Value(Table.DeathPale, dyingFor);
                var c = Math.Cos(g);
                var s = Math.Sin(g);
                for (var i = 0; i < 2; i++)
                {
                    var q = Table.CorpseWings[i];
                    Pose.Wings[i] = new P4(q.X * c - q.Z * s + moveX, q.Y, q.X * s + q.Z * c + moveZ);
                }
            }
            else
            {
                Pose.WingsOff = Pose.Pale = 0;
            }

            Pose.Mat = look ?? mat;
            Pose.Ham = _p[Table.Ham];
            Pose.Xoe = _p[Table.Rang] * Rad;
            Pose.Tho = tho;
            Pose.Vo = vo;
            Pose.Cracks = cracks;
            Pose.CoreGlow = _sit.HasValue ? 0.7 + 0.3 * muc * Math.Sin(_beat * Math.PI * 2) : 1;
            var since = time - _flashAt;
            Pose.Flash = (since >= 0 && since < 0.16 ? 0.85 * Math.Min(1, (0.16 - since) / 0.1) : 0) * (input.IsReduced ? 0.5 : 1);
            return Pose;
        }

        private static int CorpseClaw(int claw, int side) => side < 0 && claw < 2 ? 1 - claw : claw;

        private static P4 MirrorCorpse(P4 point, int side) => new(point.X * side, point.Y, point.Z, point.W);

        private static P4 DeathClawEnd(int claw, int side)
        {
            var end = Table.DeathClaws[CorpseClaw(claw, side)][^1].V;
            return new P4(end.X, end.Y * side, end.Z);
        }

        private static P4 DeathClawAt(int claw, int side, double time)
        {
            var track = Table.DeathClaws[claw];
            var before = track[^2];
            if (side > 0 || time <= before.T)
            {
                return BossMotion.Follow(track, time);
            }

            var share = Kep((time - before.T) / (track[^1].T - before.T));
            return Tron(before.V, DeathClawEnd(claw, side), share * share * share);
        }

        private static Command Holding(P4 to, double tau) => new() { Kind = Order.Hold, To = to, Tau = tau };

        private static void Lift(Claw o, P4 to, double seconds, double high)
        {
            o.Kind = Gait.Walking;
            o.From = o.At;
            o.To = to;
            o.T = 0;
            o.Long = seconds;
            o.High = high;
        }

        // tayDam: the stabbing C1 in body axes, into _stab.
        private void StabArm(double t, in BossMotion2Input input, double dir, P4 shoulder, double ox, double oz, double g)
        {
            var c = Math.Cos(dir);
            var s = Math.Sin(dir);
            var lane = Math.Min(14, input.Wall(dir));
            var cx = input.CoreX - input.X;
            var cz = input.CoreZ - input.Z;
            var ahead = cx * c + cz * s;
            var aside = cz * c - cx * s;
            var isOver = input.HasCore && ahead > 1.8 && ahead < lane - 0.8 && Math.Abs(aside) < Table.DamTruGan;
            var far = Math.Min(lane, Table.DamXa - (isOver ? Table.DamTruTon : 0));
            var lie = Mem((t - 0.95) / 0.05) * (1 - Mem((t - 1.45) / 0.25));
            var bx = input.X;
            var bz = input.Z;
            P4 World(P4 p)
            {
                var k = lie * Math.Min(0.7, p.Z) * Mem((p.X - 1.5) / 1.5);
                return new P4(bx + c * p.X - s * p.Y + Math.Cos(CameraHeading) * k, p.Z, bz + s * p.X + c * p.Y + Math.Sin(CameraHeading) * k);
            }
            var tip = BossMotion.Follow(Table.DamMui, t, far);
            var elbow = BossMotion.Follow(Table.DamKhuyu, t, far);
            var wrist = new P4(tip.X - Table.DamMong, tip.Y, tip.Z + 0.12);
            var middle = Tron(elbow, wrist, 0.5);
            if (isOver && lie > 0)
            {
                // Arches over the pillar.
                middle = Tron(middle, new P4(ahead, aside * 0.4, Table.DamTruCao), lie);
                elbow.Z += 1.2 * lie;
            }
            _stab[0] = shoulder;
            _stab[1] = ToBody(World(elbow), ox, oz, g);
            _stab[2] = ToBody(World(middle), ox, oz, g);
            _stab[3] = ToBody(World(wrist), ox, oz, g);
            _stab[4] = ToBody(World(tip), ox, oz, g);
            double length = 0;
            for (var i = 1; i <= 3; i++)
            {
                length += Len3(_stab[i] - _stab[i - 1]);
            }
            var r = Math.Max(0.67, Math.Min(1.12, Math.Sqrt(Arms[0].Length / Math.Max(1.5, length))));
            for (var i = 0; i < Joints; i++)
            {
                _stab[i].W = Arms[0].R[i] * (i == 4 ? 1 : i == 3 ? Math.Max(0.85, r) : r);
            }
        }

        private static readonly BossMotionTables.Key[]
            s_sitCo = Keys((0, 0.85), (Table.LoKhung, 0.85), (0.22, 1)),
            s_sitToi = Keys((0, -0.45), (0.05, 0.16), (0.12, 0.16), (0.34, 0)),
            s_sitThang = Keys((0, 1), (0.1, 0.9), (0.4, 0)),
            s_sitNang = Keys((0, 0), (0.1, 22), (0.4, 0)),
            s_sitDau = Keys((0, -14), (Table.LoKhung, -14), (0.24, 26), (0.45, -16), (0.6, 0)),
            s_sitHam = Keys((0, 0.8), (0.2, 1.25), (0.6, 1)),
            s_sitRang = Keys((0, -10), (0.2, 30), (0.7, 0));

        private static BossMotionTables.Key[] Keys(params (double t, double v)[] points)
        {
            var keys = new BossMotionTables.Key[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                keys[i] = new BossMotionTables.Key(points[i].t, points[i].v);
            }
            return keys;
        }
    }
}
