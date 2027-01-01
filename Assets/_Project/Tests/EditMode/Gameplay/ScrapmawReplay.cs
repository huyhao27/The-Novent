using System;
using System.Collections.Generic;
using System.Globalization;
using Novent.Gameplay.TripViews;

namespace Novent.Tests
{
    /// <summary>
    /// Replays the scripted fight of ScrapmawGolden.txt (numbers of web 164, Tools/scrapmaw3d/golden.mjs) through
    /// the C# motion. No engine types, so it also runs outside Unity.
    /// </summary>
    public sealed class ScrapmawReplay
    {
        public readonly BossMotion Motion = new();
        public readonly BossFrame Frame = new();
        public BossPose Pose;

        /// <summary>Rows compared, and the first one off by more than its tolerance.</summary>
        public int Compared;

        public string Failure;

        /// <param name="matrices">Checks the rows of solid part matrices, which need the engine.</param>
        public void Run(IEnumerable<string> lines, Action<ScrapmawReplay, string, double[]> matrices = null)
        {
            var isSet = true;
            foreach (var line in lines)
            {
                if (line.Length == 0 || Failure != null)
                {
                    continue;
                }
                var words = line.Split(' ');
                var name = words[0];
                var v = new double[words.Length - 1];
                for (var i = 0; i < v.Length; i++)
                {
                    v[i] = double.Parse(words[i + 1], CultureInfo.InvariantCulture);
                }
                if (name == "in")
                {
                    if (!isSet)
                    {
                        Frame.Set(Pose);
                    }
                    isSet = false;
                    Pose = Motion.Step(Input(v));
                    continue;
                }
                // "body" is the rings before the neck is gathered; everything after it needs the frame.
                if (name != "body" && !isSet)
                {
                    Frame.Set(Pose);
                    isSet = true;
                }
                if (name == "mouth" || name.StartsWith("hand", StringComparison.Ordinal))
                {
                    matrices?.Invoke(this, name, v);
                }
                else
                {
                    Check(name, v, Mine(name), name.StartsWith("tube", StringComparison.Ordinal) ? 2e-3 : 2e-4);
                }
            }
        }

        /// <summary>The wall distance golden2.mjs scripts.</summary>
        private static double Wall(double g) => 8 + 3 * Math.Cos(g) + 1.5 * Math.Sin(2 * g);

        /// <summary>The same for ScrapmawGolden2.txt, phase 2 (Tools/scrapmaw3d/golden2.mjs).</summary>
        public void RunPhaseTwo(IEnumerable<string> lines)
        {
            var motion = new BossMotion2();
            var wall = new Func<double, double>(Wall);
            BossPose2 pose = null;
            BossLeave leave = null;
            foreach (var line in lines)
            {
                if (line.Length == 0 || Failure != null)
                {
                    continue;
                }
                var words = line.Split(' ');
                var name = words[0];
                var v = new double[words.Length - 1];
                for (var i = 0; i < v.Length; i++)
                {
                    v[i] = double.Parse(words[i + 1], CultureInfo.InvariantCulture);
                }
                if (name == "reset")
                {
                    motion = new BossMotion2();
                }
                else if (name == "leave")
                {
                    leave ??= ScriptedLeave();
                    pose = leave.At(v[0]);
                }
                else if (name == "scene")
                {
                    var s = pose.Shape;
                    Check(name, v, new[]
                    {
                        s.Head.X, s.Head.Y, s.Head.Z, s.Tilt, s.Length, pose.Mat, pose.Ham, pose.Xoe, pose.Grown,
                        pose.GatherFrom, pose.GatherBack, pose.IsArmoured ? 1.0 : 0.0
                    }, 2e-4);
                }
                else if (name == "death")
                {
                    var s = pose.Shape;
                    var mine = new List<double>
                    {
                        s.Head.X, s.Head.Y, s.Head.Z, s.Tilt, pose.Mat, pose.Ham, pose.Xoe, pose.Vo, pose.Cracks,
                        pose.WingsOff, pose.Pale
                    };
                    if (v.Length > mine.Count)
                    {
                        foreach (var wing in pose.Wings)
                        {
                            mine.AddRange(new[] { wing.X, wing.Y, wing.Z });
                        }
                    }
                    Check(name, v, mine, 2e-4);
                }
                else if (name == "in")
                {
                    pose = motion.Step(new BossMotion2Input
                    {
                        Time = v[0], Dt = v[1], X = v[2], Z = v[3], PlayerX = v[4], PlayerZ = v[5], FaceDeg = v[6],
                        BodyHp = v[7], IsExposed = v[8] > 0, ExposedTime = v[9], Cracks = (int)v[10], HasCore = true,
                        CoreX = 48, CoreZ = 6, Attack = (int)v[11], Part = (int)v[12], T = v[13], Telegraph = v[14],
                        DirDeg = v[15], HasRam = v[16] > 0, RamX = v[17], RamZ = v[18], Wall = wall,
                        Leaving = v.Length > 19 && v[19] >= 0 ? v[19] : (double?)null,
                        IsDead = v.Length > 20 && v[20] > 0
                    });
                }
                else
                {
                    Check(name, v, Mine(name, motion, pose), 2e-4);
                }
            }
        }

        // The coil golden2.mjs scripts.
        private static BossLeave ScriptedLeave()
        {
            var coil = new P4[BossShape.BodyRings];
            for (var i = 0; i < coil.Length; i++)
            {
                var v = BossShape.BodyPlaces[i];
                coil[i] = new P4(3 * Math.Cos(6 * v), 0.6 + 2 * v, 3 * Math.Sin(6 * v), 0.3 + 0.4 * v);
            }
            return new BossLeave(coil, new P4(0.5, 2.9, -1.2), -2, 0.3, 1);
        }

        private static List<double> Mine(string name, BossMotion2 motion, BossPose2 p)
        {
            var shape = p.Shape;
            var list = new List<double>();
            switch (name)
            {
                case "body":
                    return Rings(shape.Body);
                case "back":
                    foreach (var i in Every(shape.Back.Length, 4))
                    {
                        list.Add(shape.Back[i].X);
                        list.Add(shape.Back[i].Y);
                        list.Add(shape.Back[i].Z);
                    }
                    break;
                case "head":
                    list.AddRange(new[]
                    {
                        shape.Head.X, shape.Head.Y, shape.Head.Z, shape.Tilt, shape.Length, p.Mat, p.Ham, p.Xoe, p.Vo, p.Cracks,
                        p.CoreGlow, p.Flash, motion.Heading, motion.Opening
                    });
                    break;
                case "numbers":
                    for (var i = 0; i < BossMotion2Tables.Count; i++)
                    {
                        list.Add(motion.Number(i));
                    }
                    break;
                case "claws":
                    for (var t = 0; t < BossShape2.Claws; t++)
                    {
                        var at = motion.ClawAt(t);
                        list.Add(at.X);
                        list.Add(at.Y);
                        list.Add(at.Z);
                    }
                    break;
                default:
                    foreach (var q in shape.Arms[name[^1] - '0'])
                    {
                        list.Add(q.X);
                        list.Add(q.Y);
                        list.Add(q.Z);
                        list.Add(q.W);
                    }
                    break;
            }
            return list;
        }

        public void Check(string name, double[] web, IReadOnlyList<double> mine, double tolerance)
        {
            Compared++;
            if (web.Length != mine.Count)
            {
                Failure = $"{name} row {Compared}: web has {web.Length} numbers, port {mine.Count}";
                return;
            }
            for (var i = 0; i < web.Length; i++)
            {
                if (!(Math.Abs(web[i] - mine[i]) <= tolerance))
                {
                    Failure = $"{name} row {Compared} number {i}: web {web[i]}, port {mine[i]}";
                    return;
                }
            }
        }

        private static BossMotionInput Input(double[] v) => new()
        {
            X = 48,
            Z = 6,
            Time = v[0],
            Dt = v[1],
            PlayerX = v[2],
            PlayerZ = v[3],
            BrokenN = v[4] > 0,
            BrokenS = v[5] > 0,
            BrokenE = v[6] > 0,
            HpN = v[7],
            HpS = v[8],
            HpE = v[9],
            Attack = (int)v[10],
            IsWarning = v[11] > 0,
            T = v[12],
            Telegraph = v[13],
            Dir = v[14],
            Wall = v[15]
        };

        private static IEnumerable<int> Every(int count, int step)
        {
            for (var i = 0; i < count; i++)
            {
                if (i % step == 0 || (step == 4 && i == count - 1))
                {
                    yield return i;
                }
            }
        }

        private static List<double> Rings(P4[] rings)
        {
            var list = new List<double>();
            foreach (var i in Every(rings.Length, 4))
            {
                list.Add(rings[i].X);
                list.Add(rings[i].Y);
                list.Add(rings[i].Z);
                list.Add(rings[i].W);
            }
            return list;
        }

        private List<double> Mine(string name)
        {
            var f = Frame;
            var p = Pose;
            switch (name)
            {
                case "body":
                case "skin":
                    return Rings(p.Body);
                case "claw":
                    return p.HasClaw ? Rings(p.Claw) : new List<double>();
                case "head":
                    return new List<double>
                    {
                        p.Mat, p.Cui, p.Ham, p.Xoe, p.Shake, f.HeadX, f.HeadY, f.HeadZ, f.HeadTurn,
                        f.MouthPitch, f.MouthTurn, f.MouthOpenX, f.MouthOpenY
                    };
            }
            var arm = name[^1] - '0';
            if (name.StartsWith("arm", StringComparison.Ordinal))
            {
                return Rings(p.Arms[arm]);
            }
            var tube = f.Arms[arm];
            var list = new List<double>();
            foreach (var data in new[] { tube.D, tube.U, tube.L })
            {
                foreach (var i in Every(tube.Count, 5))
                {
                    for (var c = 0; c < 4; c++)
                    {
                        list.Add(data[i * 4 + c]);
                    }
                }
            }
            return list;
        }
    }
}
