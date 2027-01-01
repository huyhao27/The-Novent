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
