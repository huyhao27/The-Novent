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
        public void MeshesAndShadersLoad()
        {
            Assert.IsNotNull(ScrapmawBody.Load());
        }
    }
}
