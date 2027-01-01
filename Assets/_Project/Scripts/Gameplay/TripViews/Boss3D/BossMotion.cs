using System;
using static Novent.Gameplay.TripViews.BossShape;
using Table = Novent.Gameplay.TripViews.BossMotionTables;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the rules show of phase 1 Scrapmaw in one frame.</summary>
    public struct BossMotionInput
    {
        /// <summary>The pillar, where the body is held, u.</summary>
        public double X, Z;

        public double PlayerX, PlayerZ, Time, Dt;

        /// <summary>Anchors in the order N, S, E: gone, and its HP while it stands.</summary>
        public bool BrokenN, BrokenS, BrokenE;

        public double HpN, HpS, HpE;

        /// <summary>-1 none, 0 stab, 1 whip, 2 sweep.</summary>
        public int Attack;

        public bool IsWarning;

        /// <summary>Seconds into the current part, seconds of the warning, heading rad.</summary>
        public double T, Telegraph, Dir;

        /// <summary>u from the pillar to the wall along the strike.</summary>
        public double Wall;

        public bool IsReduced;

        public bool Broken(int i) => i == 0 ? BrokenN : i == 1 ? BrokenS : BrokenE;

        public double Hp(int i) => Broken(i) ? 0 : i == 0 ? HpN : i == 1 ? HpS : HpE;
    }

    /// <summary>The rings and angles of one frame, web axes: game x, height, game z from the pillar.</summary>
    public sealed class BossPose
    {
        public readonly P4[] Body = new P4[BodyRings];
        public readonly P4[][] Arms = { new P4[ArmRings], new P4[ArmRings], new P4[ArmRings] };
        public readonly P4[] Claw = new P4[ClawRings];
        public bool HasClaw;

        /// <summary>Where the claw points, and 1 closed to 0 spread.</summary>
        public P4 ClawAim;

        public double ClawClosed;
        public BossBody Pose;

        /// <summary>Heading of the mouth, nod down, jaw opening, tooth flare.</summary>
        public double Mat, Cui, Ham, Xoe, Shake;
    }

    /// <summary>
    /// Phase 1 motion, a port of createDongTac in web 164 trum-3d/dong-tac.mjs (with the attack counting of
    /// noi.mjs). Picture only: it reads the attack and never writes back. Allocates only when an attack starts.
    /// </summary>
    public sealed class BossMotion
    {
        private const double CameraHeading = -135 * Rad;
        private const double BlinkGap = 0.34;
        private static readonly double[] s_rest = { 0, 0, 0, 0, 0, 1, 0 };

        private sealed class Arm
        {
            public int Key, Name, Anchor = -1;
            public double T, Goc, D;
            public double? Cancelled;
            public bool HasLanded;
        }

        private struct Neo
        {
            public double? Hp, Torn, FullHp, IdleHeading;
            public double Hit, HitAt, IdleSince;
            public bool IsSeen;
        }

        public readonly BossPose Pose = new();

        private readonly Neo[] _neo = new Neo[3];
        private readonly System.Collections.Generic.List<Arm> _arms = new(4);
        private readonly double[] _body = (double[])s_rest.Clone();
        private readonly P4[] _work = new P4[ArmRings];
        private readonly P4[] _work2 = new P4[ArmRings];
        private readonly P4[] _curve = new P4[4];
        private double? _looking;
        private double? _lowerHeading;
        private double _toCamera = 1;
        private int _current = -1;
        private int _serial;
        private int _lastName = -1;
        private bool _wasWarning;
        private double _lastT;
        private double _turnedAt = -9, _turnSide, _turnBy, _lastImpact = -9;
        private int _lastWhip = -1;

        public static double Ease(Table.Ease ease, double t) => ease switch
        {
            Table.Ease.In => t * t * t,
            Table.Ease.Out => 1 - Math.Pow(1 - t, 3),
            Table.Ease.Even => t,
            _ => Mem(t)
        };

        // theoMoc over numbers or points; a wall key takes its X from the strike.
        internal static P4 Follow(Table.Key[] keys, double t, double wall = 0)
        {
            P4 At(in Table.Key key) => key.IsWall ? new P4(wall, key.V.Y, key.V.Z) : key.V;
            if (t <= keys[0].T)
            {
                return At(keys[0]);
            }
            for (var i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].T)
                {
                    continue;
                }
                var k = Ease(keys[i].Ease, (t - keys[i - 1].T) / (keys[i].T - keys[i - 1].T));
                return Tron(At(keys[i - 1]), At(keys[i]), k);
            }
            return At(keys[^1]);
        }

        private static double Value(Table.Key[] keys, double t) => Follow(keys, t).X;

        /// <summary>Seconds of the motion table that match the running attack (gioBang).</summary>
        public static double TableSeconds(int name, bool isWarning, double t, double telegraph)
        {
            var bao = Table.Bao[name];
            if (!isWarning)
            {
                return bao + Math.Max(0, t);
            }
            return t < telegraph - 0.3 ? (t * (bao - 0.3)) / Math.Max(0.01, telegraph - 0.3) : bao - (telegraph - t);
        }

        private static bool Within(double from, double to, double t) => t > from && t < to;

        public BossPose Step(in BossMotionInput input)
        {
            var time = input.Time;
            var dt = input.Dt;
            var towardsPlayer = Math.Atan2(input.PlayerZ - input.Z, input.PlayerX - input.X);

            // Anchors: hit, torn.
            for (var a = 0; a < 3; a++)
            {
                ref var n = ref _neo[a];
                var broken = input.Broken(a);
                var hp = input.Hp(a);
                if (!n.IsSeen)
                {
                    n.IsSeen = true;
                    n.Hp = broken ? null : hp;
                    n.Hit = -9;
                    n.Torn = broken ? -99 : null;
                }
                if (n.Hp.HasValue && hp < n.Hp.Value - 1e-9)
                {
                    n.Hit = time;
                    n.HitAt = 2.8;
                    var tip = AnchorTips[a];
                    var side = Math.Sign(Goc(Math.Atan2(tip.Y, tip.X) - (_looking ?? towardsPlayer)));
                    _turnSide = side == 0 ? 1 : side;
                    _turnBy = time - _turnedAt >= Table.NgoanhCach ? Table.Ngoanh : Table.NgoanhNho;
                    if (_turnBy == Table.Ngoanh || time - _turnedAt > 0.6)
                    {
                        _turnedAt = time;
                    }
                }
                if (!broken)
                {
                    n.Torn = null;
                    if (!n.Hp.HasValue || hp > n.Hp.Value)
                    {
                        n.Hit = -9;
                    }
                }
                else if (!n.Torn.HasValue)
                {
                    n.Torn = time;
                    foreach (var arm in _arms)
                    {
                        if (!arm.Cancelled.HasValue && arm.T < Table.Bao[arm.Name])
                        {
                            arm.Cancelled = 0;
                        }
                    }
                }
                n.Hp = broken ? 0 : hp;
            }
            var lastTorn = -99.0;
            for (var a = 0; a < 3; a++)
            {
                lastTorn = Math.Max(lastTorn, _neo[a].Torn ?? -99);
            }
            var sinceTorn = time - lastTorn;

            // Limbs.
            var isAttacking = input.Attack >= 0;
            if (isAttacking)
            {
                if (_lastName != input.Attack || (input.IsWarning && (!_wasWarning || input.T < _lastT)))
                {
                    _serial++;
                }
                _lastName = input.Attack;
                _wasWarning = input.IsWarning;
                _lastT = input.T;
                Arm found = null;
                foreach (var arm in _arms)
                {
                    if (arm.Key == _serial && !arm.Cancelled.HasValue)
                    {
                        found = arm;
                    }
                }
                if (found == null)
                {
                    found = new Arm { Key = _serial, Name = input.Attack };
                    if (input.Attack == 1)
                    {
                        var first = -1;
                        var other = -1;
                        for (var a = 0; a < 3; a++)
                        {
                            if (!input.Broken(a))
                            {
                                continue;
                            }
                            first = first < 0 ? a : first;
                            other = other < 0 && a != _lastWhip ? a : other;
                        }
                        found.Anchor = other >= 0 ? other : first;
                        _lastWhip = found.Anchor;
                    }
                    else
                    {
                        _arms.RemoveAll(arm => arm.Name != 1);
                    }
                    _arms.Add(found);
                }
                found.T = TableSeconds(input.Attack, input.IsWarning, input.T, input.Telegraph);
                found.Goc = input.Dir;
                found.D = input.Wall;
                _current = _serial;
            }
            else
            {
                _lastName = -1;
            }

            Arm main = null;
            for (var i = _arms.Count - 1; i >= 0; i--)
            {
                var arm = _arms[i];
                var isRunning = isAttacking && arm.Key == _current && !arm.Cancelled.HasValue;
                if (arm.Cancelled.HasValue)
                {
                    arm.Cancelled += dt;
                }
                else if (!isRunning)
                {
                    if (arm.T < Table.Bao[arm.Name] - 1e-6)
                    {
                        arm.Cancelled = 0;
                    }
                    else
                    {
                        arm.T += dt;
                    }
                }
                if (!arm.Cancelled.HasValue && !arm.HasLanded && arm.Name != 2 && arm.T >= Table.Bao[arm.Name])
                {
                    arm.HasLanded = true;
                    _lastImpact = time - (arm.T - Table.Bao[arm.Name]);
                }
                if (arm.Cancelled.HasValue ? arm.Cancelled.Value >= 0.4 : arm.T >= Table.Het[arm.Name])
                {
                    _arms.RemoveAt(i);
                }
            }
            foreach (var arm in _arms)
            {
                if (!arm.Cancelled.HasValue && arm.Key == _current)
                {
                    main = arm;
                    break;
                }
            }

            // Body.
            var blend = 1 - Math.Exp(-dt / (main != null && main.T > 0.85 ? 0.012 : 0.06));
            for (var i = 0; i < _body.Length; i++)
            {
                var target = main != null ? Value(Table.Than[main.Name][i], main.T) : s_rest[i];
                _body[i] += (target - _body[i]) * blend;
            }
            var van = _body[0];
            var siet = _body[1];
            var ha = _body[2];
            var lao = _body[3];
            var move = input.IsReduced ? 0.0 : 1.0;
            var look = main?.Goc ?? towardsPlayer;
            _looking ??= look;
            var turn = Goc(look - _looking.Value);
            var most = Table.NhinToc * Rad * dt;
            _looking += Math.Max(-most, Math.Min(most, turn * (1 - Math.Exp(-dt / Table.NhinTre))));
            var looking = _looking.Value;
            _toCamera += ((main != null ? 0 : 1) - _toCamera) * (1 - Math.Exp(-dt / 0.08));
            var tN = time - _turnedAt;
            var aside = tN < 0 || tN > Table.NgoanhToi + Table.NgoanhVe ? 0
                : _turnSide * Math.Min(_turnBy, main != null ? Table.NgoanhNho : Table.Ngoanh) * Rad
                    * (tN < Table.NgoanhToi ? Mem(tN / Table.NgoanhToi) : 1 - Mem((tN - Table.NgoanhToi) / Table.NgoanhVe));
            var gam = sinceTorn < Table.DutHet ? Value(Table.Gam, sinceTorn) : 0;
            var mat = looking - DauVeCamera * _toCamera * Math.Sin(looking - CameraHeading) + aside;
            var gDau = looking + LechDau(looking) + Math.PI / 2 + aside * 0.4;
            _lowerHeading ??= CameraHeading + LechDau(CameraHeading) + Math.PI / 2;
            var off = Goc(gDau - _lowerHeading.Value);
            var held = Math.Max(-BossShape.Lech * Rad, Math.Min(BossShape.Lech * Rad, off));
            _lowerHeading += (off - held) * (1 - Math.Exp(-dt / 0.1));
            var lower = _lowerHeading.Value;
            var lunge = main?.Goc ?? looking;
            var jolt = sinceTorn < 0.3 ? -0.25 * Math.Sin(Math.PI * Kep(sinceTorn / 0.3)) : 0;
            var body = new BossBody
            {
                GDau = lower + Goc(gDau - lower),
                GDuoi = lower,
                Van = van * Rad + (sinceTorn < 0.5 ? 20 * Rad * Math.Sin(Math.PI * Kep(sinceTorn / 0.5)) : 0),
                Siet = siet,
                Ha = ha,
                NgaX = Math.Cos(lunge) * (lao + jolt),
                NgaZ = Math.Sin(lunge) * (lao + jolt),
                Tho = input.IsReduced ? null : time
            };
            var pose = Pose;
            HangThan(body, pose.Body);
            pose.Pose = body;
            pose.Mat = mat;
            pose.Cui = (_body[4] - Table.NguaGam * gam) * Rad;
            pose.Ham = _body[5] + Table.HaGam * gam;
            pose.Xoe = (_body[6] + Table.XoeGam * gam) * Rad;

            Arms(input, main, move);
            Claw();
            var sinceImpact = time - _lastImpact;
            pose.Shake = input.IsReduced || sinceImpact > 0.25 ? 0 : 0.05 * (1 - sinceImpact / 0.25) * Math.Sin(time * 70);
            return pose;
        }

        // Loose drift of a torn arm, (along, across, height) from the way it grows.
        private static P4 Drift(double u, double t, double lech, double nang)
        {
            var s = Math.Sin((t * 2 * Math.PI) / Table.VungNhip + lech - 0.9 * u);
            var s2 = Math.Sin((t * 2 * Math.PI) / Table.VungNhipPhu + lech * 2 - 1.2 * u);
            var nghi = new P4(1.5 + Table.VungRa * Math.Sin(u * 1.4), (0.3 + Table.VungNgang * s) * u * u + 0.4 * s2 * u,
                Table.VungCao + 0.5 * Math.Sin(Math.PI * u) * (1 + 0.3 * s2) - 0.62 * u);
            if (nang == 0)
            {
                return nghi;
            }
            var q = Cong(Table.LuiDang, u);
            return Tron(nghi, new P4(q.X + 0.35 * s2 * u * u, q.Y + 0.8 * s * u * u, q.Z + 0.3 * s * u * u), nang);
        }

        // vongQuat: rise like a scorpion's tail, then slam from root to tip. Fills _work.
        private void Whip(double moment, double reach, double t, double lech, bool isLow, double nang)
        {
            var nga = Value(Table.QuatNga, moment);
            var before = _work2;
            var slam = _work;
            var allDown = true;
            for (var i = 0; i < ArmRings; i++)
            {
                var u = Kep(ArmPlaces[i]);
                var up = Cong(Table.QuatDung, u);
                if (isLow)
                {
                    var a = 5.4 * u;
                    var r = 1.15 - 0.55 * u;
                    up = new P4(2.7 + r * Math.Sin(a) * 0.9, r * (Math.Cos(a) - 1) + r, 0.5 + 0.2 * u);
                }
                else
                {
                    up = new P4(up.X - 0.6 * nga * u, up.Y, up.Z - 0.3 * nga * u * u);
                }
                before[i] = Tron(Drift(u, t, lech, nang), up, Mem((moment - 0.2 - 0.12 * u) / 0.5));
                allDown &= Mem((moment - 0.94 - 0.06 * u) / 0.1) >= 1;
            }
            P4 Down(int i)
            {
                var u = Kep(ArmPlaces[i]);
                return new P4(Table.QuatGoc + (reach - Table.QuatGoc) * u, 0, u < 0.16 ? 1.0 + (Table.San - 1.0) * Mem(u / 0.16) : Table.San);
            }
            double K(int i) => Mem((moment - 0.94 - 0.06 * Kep(ArmPlaces[i])) / 0.1);
            var previousDown = Down(0);
            slam[0] = Tron(before[0], previousDown, K(0));
            var chain = slam[0];
            for (var i = 1; i < ArmRings; i++)
            {
                var down = Down(i);
                var a = before[i] - before[i - 1];
                var b = down - previousDown;
                previousDown = down;
                var la = Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z);
                var lb = Math.Sqrt(b.X * b.X + b.Y * b.Y + b.Z * b.Z);
                var k = K(i);
                var over = isLow ? 0 : 0.9 * Math.Sin(Math.PI * k);
                var d = a * ((1 - k) / (la == 0 ? 1 : la)) + b * (k / (lb == 0 ? 1 : lb));
                d.Z += over;
                var len = Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
                chain += d * ((la + (lb - la) * k) / (len == 0 ? 1 : len));
                slam[i] = chain;
            }
            var first = K(0);
            for (var i = 0; i < ArmRings; i++)
            {
                var u = Kep(ArmPlaces[i]);
                var k = K(i);
                var p = k >= 1 && allDown ? Down(i)
                    : k <= 0 && first <= 0 ? before[i]
                    : new P4(slam[i].X, slam[i].Y, Math.Max(Table.San, slam[i].Z));
                if (Within(0.75, 0.95, moment))
                {
                    p.Y += 0.06 * u * Math.Sin(moment * 200);
                }
                if (Within(1.17, 1.35, moment))
                {
                    p.Y += 0.15 * Math.Sin(Math.PI * Kep((u - (moment - 1.17) / 0.18 + 0.2) / 0.4)) * (1 - 0.7 * u);
                }
                if (moment > 1.35)
                {
                    p.Z += 0.32 * Math.Sin(Math.PI * Kep((moment - 1.35) / 0.17)) * u;
                    p = Tron(p, Drift(u, t, lech, 1), Mem((moment - 1.45 - 0.35 * u) / 0.6));
                }
                _work[i] = p;
            }
        }

        // Lifted arms sit off their lane on screen by their height, so lying ones shift towards the camera.
        private static P4 IntoLane(P4 p, double d, double k)
        {
            var v = k * Math.Min(0.7, p.Y) * Mem((d - 1.5) / 1.5);
            p.X += Math.Cos(CameraHeading) * v;
            p.Z += Math.Sin(CameraHeading) * v;
            return p;
        }

        private void Arms(in BossMotionInput input, Arm main, double move)
        {
            var time = input.Time;
            var pose = Pose;
            var hang = pose.Body;
            Arm whip = null;
            foreach (var arm in _arms)
            {
                if (arm.Name == 1 && arm.Anchor >= 0)
                {
                    whip = arm;
                    break;
                }
            }
            var kick = main != null && main.Name == 0 && main.T > 1 && main.T < 1.4 ? (1.4 - main.T) / 0.4 : 0;
            var sinceImpact = time - _lastImpact;
            for (var a = 0; a < 3; a++)
            {
                ref var n = ref _neo[a];
                var tip = AnchorTips[a];
                var ex = tip.X;
                var ez = tip.Y;
                var eh = tip.Z;
                var xa = Math.Sqrt(ex * ex + ez * ez);
                var ux = ex / xa;
                var uz = ez / xa;
                var result = pose.Arms[a];
                var broken = input.Broken(a);
                if (!broken || time - n.Torn.Value < Table.DutKhung)
                {
                    // Stretched to its anchor.
                    var g = GocXucTu(hang, ux, uz);
                    var along = main != null ? ux * Math.Cos(main.Goc) + uz * Math.Sin(main.Goc) : 0;
                    var sag = Table.Vong - Table.VongTho * move * NhipTho(time) + kick * (along > 0 ? 0.15 : -0.25);
                    var tT = time - n.Hit;
                    var hp = broken ? 1 : input.Hp(a);
                    n.FullHp ??= hp;
                    var shake = move * (Table.Rung + Table.RungYeu * (1 - hp / Math.Max(1, n.FullHp.Value))
                        + (sinceImpact < 0.25 ? 0.05 * (1 - sinceImpact / 0.25) : 0));
                    var v = new P4(ex - g.X, eh - g.Y, ez - g.Z);
                    var length = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
                    for (var i = 0; i < ArmRings; i++)
                    {
                        var u = ArmPlaces[i];
                        var s = Math.Min(length, u * 6.6 <= 2.2 ? u * 6.6 : 2.2 + ((u * 6.6 - 2.2) / 4.4) * (length - 2.2));
                        var t = Math.Max(0, s / length);
                        var across = shake * Math.Sin(Math.PI * Kep(s / length)) * Math.Sin(time * 38 + s * 1.7);
                        if (tT >= 0 && tT < Table.TrungDai)
                        {
                            var fade = Math.Pow(1 - tT / Table.TrungDai, 2) * Kep(tT / 0.05);
                            for (var d = -1; d <= 1; d += 2)
                            {
                                var x = (s - n.HitAt - d * Table.TrungSong * Math.Max(0, tT - 0.05)) / 0.7;
                                across += Table.TrungLech * fade * Math.Exp(-(x * x)) * (tT < 0.05 ? 0.5 : 1);
                            }
                        }
                        result[i] = new P4(g.X + (v.X * s) / length - uz * across, g.Y + (v.Y * s) / length - sag * 4 * t * (1 - t),
                            g.Z + (v.Z * s) / length + ux * across, DayTu(s, length, g.W));
                    }
                    continue;
                }

                // Torn: whipping, flying after the tear, or drifting.
                var beat = AnchorIds[a][4] * 1.7;
                var mine = whip != null && whip.Anchor == a ? whip : null;
                var goc0 = Math.Atan2(uz, ux);
                var nang = n.IdleHeading.HasValue ? 1 - Mem((time - n.IdleSince) / Table.LuiDai) : 0;
                var heading = goc0 + Goc((n.IdleHeading ?? goc0) - goc0) * nang;
                var rut = 1.0;
                if (mine != null)
                {
                    var t = mine.T;
                    var k = Mem((t - 0.1) / 0.6) * (mine.Cancelled.HasValue ? 1 - Mem(mine.Cancelled.Value / 0.4) : 1);
                    heading += Goc(mine.Goc - heading) * k;
                    if (t > 1.45 && !mine.Cancelled.HasValue)
                    {
                        var side = CameraHeading + (Goc(mine.Goc - CameraHeading) < 0 ? -1 : 1) * Table.LuiLech * Rad;
                        heading = mine.Goc + Goc(side - mine.Goc) * Mem((t - Table.LuiTu) / 0.5);
                        n.IdleHeading = heading;
                        n.IdleSince = time + Table.LuiCho;
                    }
                    var isLow = false;
                    for (var o = 0; o < 3; o++)
                    {
                        isLow |= !input.Broken(o) && Math.Abs(Goc(Math.Atan2(AnchorTips[o].Y, AnchorTips[o].X) - mine.Goc)) < 15 * Rad;
                    }
                    Whip(t, mine.D, time * move, beat, isLow, nang);
                    if (mine.Cancelled.HasValue)
                    {
                        var kh = Mem(mine.Cancelled.Value / 0.35);
                        for (var i = 0; i < ArmRings; i++)
                        {
                            var q = Drift(Kep(ArmPlaces[i]), time * move, beat, nang);
                            var v = Tron(_work[i], q, kh);
                            v.Z += 1.2 * Math.Sin(Math.PI * kh) * ArmPlaces[i];
                            _work[i] = v;
                        }
                    }
                }
                else
                {
                    for (var i = 0; i < ArmRings; i++)
                    {
                        _work[i] = Drift(Kep(ArmPlaces[i]), time * move, beat, nang);
                    }
                }
                var root = GocXucTu(hang, Math.Cos(heading), Math.Sin(heading));
                var tD = time - n.Torn.Value;
                var c = Math.Cos(heading);
                var s0 = Math.Sin(heading);
                var long0 = mine != null ? 9 : 6.6;
                var inLane = mine != null && !mine.Cancelled.HasValue ? Mem((mine.T - 1) / 0.08) * (1 - Mem((mine.T - 1.5) / 0.4)) : 0;
                for (var i = 0; i < ArmRings; i++)
                {
                    var d = _work[i];
                    var u = Kep(ArmPlaces[i]);
                    var p = IntoLane(new P4(d.X * c - d.Y * s0, d.Z, d.X * s0 + d.Y * c), d.X, inLane);
                    if (tD < Table.DutHet)
                    {
                        // Springs back like elastic, lashes three times, then falls.
                        var taut = new P4(ux * (1.4 + (xa - 1.4) * u), root.Y + (eh - root.Y) * u, uz * (1.4 + (xa - 1.4) * u));
                        var back = Cong(Table.SauLung, u);
                        var swing = Value(Table.DutBien, tD) * u;
                        var vg = ((tD - 0.3) / Table.DutNhip) * Math.PI * 2 - Table.DutTre * u;
                        var outside = Mem((tD - 0.28) / 0.25);
                        var qx = back.X * (1 - outside) + (1.4 + 2.9 * u) * outside + 0.4 * swing * Math.Cos(vg);
                        var qy = back.Y * (1 - outside) + (1.3 + 1.5 * u) * outside + 0.35 * swing * Math.Cos(vg * 0.5);
                        var qz = swing * Math.Sin(vg);
                        var flung = new P4(ux * qx - uz * qz, Math.Max(0.35, qy), uz * qx + ux * qz);
                        p = Tron(Tron(taut, flung, Mem((tD - Table.DutKhung - Table.BatTre * u) / Table.BatDai)), p, Mem((tD - 1.1) / 0.4));
                    }
                    var kg = Mem(u / 0.12);
                    var q = Tron(new P4(root.X, root.Y, root.Z), p, kg * rut);
                    result[i] = new P4(q.X, Math.Max(0.3, q.Y), q.Z,
                        DayTu(u * long0, long0, root.W, 0.3) * (1 - 0.88 * Mem((u - 0.68) / 0.32)) * (0.25 + 0.75 * rut) * (1 + 0.3 * inLane));
                }
            }
        }

        private void Claw()
        {
            var pose = Pose;
            pose.HasClaw = false;
            Arm limb = null;
            foreach (var arm in _arms)
            {
                if (arm.Name != 1)
                {
                    limb = arm;
                    break;
                }
            }
            if (limb == null)
            {
                return;
            }
            var isStab = limb.Name == 0;
            var t = limb.T;
            var isHidden = limb.Cancelled.HasValue ? limb.Cancelled.Value > 0.3 : t > Table.Het[limb.Name] - 0.03 || t < 0.02;
            if (isHidden)
            {
                return;
            }
            var c = Math.Cos(limb.Goc);
            var s = Math.Sin(limb.Goc);
            var ring = pose.Claw;
            if (isStab)
            {
                Stab(t, limb.D, _work);
            }
            else
            {
                var g = Value(Table.QuetGoc, t);
                var reach = Value(Table.QuetVuon, t);
                var trail = Value(Table.QuetTre, t);
                for (var i = 0; i < ClawRings; i++)
                {
                    var u = i / (double)(ClawRings - 1);
                    var a = (g - trail * u * u) * Rad;
                    var d = 1.3 + (1.7 + (4 - 1.7) * reach - 1.3) * u;
                    _work[i] = new P4(Math.Cos(a) * d, Math.Sin(a) * d, 0.5 + 0.35 * Math.Sin(Math.PI * u) * (t < 1.24 ? 1 : 0.2), 0.42 - 0.12 * u);
                }
            }
            if (limb.Cancelled.HasValue)
            {
                var kh = Mem(limb.Cancelled.Value / 0.3);
                Stab(0, limb.D, _work2);
                for (var i = 0; i < ClawRings; i++)
                {
                    var v = Tron(_work[i], _work2[i], kh);
                    v.Z += (t > 0.88 ? 1.4 : 0.3) * Math.Sin(Math.PI * kh) * (i / (double)ClawRings);
                    _work[i] = v;
                }
            }
            var inLane = isStab && !limb.Cancelled.HasValue ? Mem((t - 0.95) / 0.05) * (1 - Mem((t - 1.45) / 0.25)) : 0;
            for (var i = 0; i < ClawRings; i++)
            {
                var d = _work[i];
                ring[i] = IntoLane(new P4(d.X * c - d.Y * s, d.Z, d.X * s + d.Y * c, d.W), d.X, inLane);
            }
            var tip = ring[ClawRings - 1];
            var near = ring[ClawRings - 2];
            pose.ClawAim = new P4(tip.X - near.X, tip.Y - near.Y, tip.Z - near.Z);
            if (isStab && t > 0.2 && t < 1.5)
            {
                pose.ClawAim = new P4(c, t < 0.9 ? -0.12 : 0, s);
            }
            pose.ClawClosed = isStab ? Value(Table.DamChum, t) : 0.2;
            pose.HasClaw = true;
        }

        // vongDam: (along, across, height, radius).
        private void Stab(double t, double wall, P4[] into)
        {
            var ngon = Follow(Table.DamNgon, t, wall + Table.DamNgap);
            var elbow = Follow(Table.DamKhuyu, t);
            var shoulder = Table.DamGoc;
            var tremble = Within(0.72, 0.94, t) ? 0.03 * Math.Sin(t * 260) : 0;
            var k = (t - 1.09) / (1.3 - 1.09);
            var across = Within(1.09, 1.3, t) ? 0.1 * Math.Sin((t - 1.09) * 90) * (1 - k) : 0;
            var lift = 0.15 * Mem((t - 1.25) / 0.2) * (1 - Mem((t - 1.55) / 0.2));
            var dx = ngon.X - shoulder.X;
            var length = Math.Sqrt(dx * dx + ngon.Y * ngon.Y + ngon.Z * ngon.Z);
            var middle = Tron(elbow, ngon, 0.5);
            middle.Z += lift;
            _curve[0] = shoulder;
            _curve[1] = elbow;
            _curve[2] = middle;
            _curve[3] = ngon;
            for (var i = 0; i < ClawRings; i++)
            {
                var u = i / (double)(ClawRings - 1);
                var p = Cong(_curve, u);
                if (t >= 0.99 && t <= 1.25 && p.X > 2.6)
                {
                    p.Z = Math.Min(p.Z, Table.San + 0.04);
                }
                p.Y += across * Math.Sin(Math.PI * u) + tremble * u;
                p.W = (0.42 - 0.12 * u) * Math.Min(1, Math.Sqrt(9 / Math.Max(9, length)));
                into[i] = p;
            }
        }
    }
}
