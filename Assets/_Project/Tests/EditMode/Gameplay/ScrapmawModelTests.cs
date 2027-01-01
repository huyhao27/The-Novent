using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests
{
    public class ScrapmawModelTests
    {
        private const string Golden = "Assets/_Project/Tests/EditMode/Gameplay/ScrapmawGolden.txt";

        // Rule state to picture over a whole scripted fight: idle, stab, sweep, hit, anchor torn, whip, cancel.
        [Test]
        public void PhaseOneMotionFollowsTheWeb()
        {
            var solids = new Matrix4x4[6];
            var replay = new ScrapmawReplay();
            replay.Run(File.ReadLines(Golden), (r, name, web) =>
            {
                ScrapmawBody.Solids(r.Frame, r.Pose, solids);
                var matrix = solids[name == "mouth" ? 0 : 2 + name[^1] - '0'];
                var mine = new List<double>();
                for (var i = 0; i < 16; i++)
                {
                    mine.Add(matrix[i]);
                }
                r.Check(name, web, mine, 2e-3);
            });

            Assert.IsNull(replay.Failure);
            Assert.Greater(replay.Compared, 500);
        }

        // Lurking, three charges, ram and core open, stab, tail, cracks.
        [Test]
        public void PhaseTwoMotionFollowsTheWeb()
        {
            var replay = new ScrapmawReplay();
            replay.RunPhaseTwo(File.ReadLines("Assets/_Project/Tests/EditMode/Gameplay/ScrapmawGolden2.txt"));

            Assert.IsNull(replay.Failure);
            Assert.Greater(replay.Compared, 1000);
        }

        [Test]
        public void Step_FilmedDeathStaggersAndHoldsUntilCameraArrives()
        {
            var motion = new BossMotion2();
            var input = new BossMotion2Input
            {
                IsDead = true, IsDeathFilmed = true, IsCameraApproaching = true,
                DeathLanding = (6, 0), Attack = -1, Dt = 0.02
            };
            var initialWing = motion.Step(input).Wings[0].X;
            for (var i = 1; i <= 100; i++)
            {
                input.Time = i * input.Dt;
                var pose = motion.Step(input);
                if (i == 21 || i == 41 || i == 61)
                {
                    var traveled = (i - 21) / 10.0;
                    Assert.That(pose.Wings[0].X - initialWing, Is.EqualTo(traveled).Within(1e-6));
                }
            }
            Assert.That(motion.Pose.Pale, Is.Zero);

            input.IsCameraApproaching = false;
            for (var i = 101; i <= 200; i++)
            {
                input.Time = i * input.Dt;
                motion.Step(input);
            }
            Assert.That(motion.Pose.Pale, Is.EqualTo(1));
            Assert.That(motion.Pose.Wings[0].X - initialWing, Is.EqualTo(6).Within(1e-6));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Step_UnfilmedDeathFallsWithoutHoldingAndUsesMirroredHead(bool reduced)
        {
            var motion = new BossMotion2();
            var input = new BossMotion2Input
            {
                IsDead = true, IsReduced = reduced, DeathLanding = (6, 0), Attack = -1, Dt = 0.02
            };
            var initialWing = motion.Step(input).Wings[0].X;
            for (var i = 1; i <= 100; i++)
            {
                input.Time = i * input.Dt;
                motion.Step(input);
                if (i == 41)
                {
                    Assert.That(motion.Pose.Pale, Is.GreaterThan(0));
                    Assert.That(motion.Pose.Wings[0].X - initialWing, Is.LessThan(2));
                }
            }
            Assert.That(motion.Pose.Wings[0].X - initialWing, Is.EqualTo(6).Within(1e-6));
            var normalYaw = motion.Pose.Mat;

            input.IsCorpseMirrored = true;
            input.IsCorpseSettled = true;
            var mirror = new BossMotion2().Step(input);
            Assert.That(mirror.Pale, Is.EqualTo(1));
            Assert.That(normalYaw - mirror.Mat, Is.EqualTo(44 * System.Math.PI / 180).Within(1e-6));
        }

        [Test]
        public void MeshesAndShadersLoad()
        {
            Assert.IsNotNull(ScrapmawBody.Load());
        }
    }
}
