using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Map.Generation;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    /// <summary>
    /// Known seeds must keep giving the recorded maps. The recording is the design's generator with one change: gaps
    /// under SolidShape.TouchTolerance count as touching. Without it most seeds give slightly different maps.
    /// </summary>
    public sealed class MapBuilderGoldenTests
    {
        // Recorded with three decimals; positions are floats of up to 500 u.
        private const double Tolerance = 0.0011;

        private static readonly JObject s_golden = GoldenFiles.Read("maps.json");

        private static IEnumerable<TestCaseData> Cases()
        {
            foreach (JToken map in s_golden["maps"])
            {
                yield return new TestCaseData(map).SetName($"{{m}}({map["seed"]}, {map["phase"]})");
            }
        }

        [Test]
        public void Mulberry32_KnownSeed_GivesRecordedStream()
        {
            JToken expected = s_golden["rng"];
            var random = new Mulberry32((uint)expected["seed"]);

            foreach (JToken value in expected["values"])
            {
                Assert.That(random.Next(), Is.EqualTo((double)value).Within(1e-15));
            }

            Assert.That(Mulberry32.Hash(267, "loot"), Is.EqualTo((uint)expected["hash"]));
            Assert.That(random.Fork("TN-001").Next(), Is.EqualTo((double)expected["fork"]).Within(1e-15));
        }

        [TestCaseSource(nameof(Cases))]
        public void BuildBelt_KnownSeed_MatchesRecordedMap(JToken expected)
        {
            AssertMatches(MapTestContent.Builder.BuildBelt((uint)expected["seed"], PhaseOf(expected)), expected);
        }

        [Test]
        public void BuildExample_KnownSeed_MatchesRecordedMap()
        {
            JToken expected = s_golden["example"];
            AssertMatches(MapTestContent.Builder.BuildExample((uint)expected["seed"], PhaseOf(expected)), expected);
        }

        [TestCaseSource(nameof(Cases))]
        public void BuildCinder_KnownSeed_MatchesRecordedLoot(JToken expected)
        {
            uint seed = (uint)expected["seed"];
            MapScene cinder = MapTestContent.Builder.BuildCinder(seed, _ => false);
            IReadOnlyList<MapNode> bossLoot = MapTestContent.Builder.BuildBossLoot(seed, new Vector2(50f, 5f), _ => false);

            AssertRows("boxes", cinder.Nodes.Select(NodeRow), expected["boxes"]);
            AssertRows("bossLoot", bossLoot.Select(NodeRow), expected["bossLoot"]);
        }

        [Test]
        public void BuildCinder_AnySeed_HasRecordedWallsDoorsHazardsAndBeacons()
        {
            JToken expected = s_golden["cinder"];
            MapScene cinder = MapTestContent.Builder.BuildCinder(1, _ => false);
            int doorCount = cinder.Doors.Count;

            // The doors come last among the solids.
            IReadOnlyList<MapSolid> solids = cinder.Geometry.Solids;
            AssertRows("solids", solids.Take(solids.Count - doorCount).Select(SolidRow), SplitRows(expected["solids"]));
            AssertRows("doors", solids.Skip(solids.Count - doorCount).Select(SolidRow), SplitRows(expected["doors"]));
            AssertRows("hazards", cinder.Hazards.Select(HazardRow), expected["hazards"]);
            AssertRows(
                "beacons",
                cinder.Beacons.Select(beacon => new object[] { beacon.Id, beacon.Position.x, beacon.Position.y, beacon.RequiredDoorId }),
                expected["beacons"]);
        }

        [TestCase(DayPhase.Morning)]
        [TestCase(DayPhase.Afternoon)]
        [TestCase(DayPhase.Evening)]
        public void BuildBeltAndExample_ManySeeds_KeepDriftlifeAwayFromTheAirlock(DayPhase phase)
        {
            for (uint seed = 1; seed <= 30; seed++)
            {
                foreach (MapScene scene in new[]
                         {
                             MapTestContent.Builder.BuildBelt(seed, phase), MapTestContent.Builder.BuildExample(seed, phase)
                         })
                {
                    float Distance(CreatureSite group) => Vector2.Distance(group.Position, scene.AirlockPoint.Value);
                    Assert.That(scene.Creatures.Where(group => Distance(group) < 40f), Is.Empty, $"seed {seed}");
                    // The group that teaches catching waits just outside.
                    Assert.That(
                        scene.Creatures.Any(group => group.SpeciesId == "DL-G01" && group.Id.StartsWith("EMBER:", StringComparison.Ordinal)
                            && Distance(group) >= 43.9f && Distance(group) <= 48.1f),
                        Is.True, $"seed {seed}");
                }
            }
        }

        private static DayPhase PhaseOf(JToken map)
        {
            return (string)map["phase"] == "Morning" ? DayPhase.Morning : DayPhase.Evening;
        }

        private static void AssertMatches(MapScene scene, JToken expected)
        {
            IReadOnlyList<MapSolid> solids = scene.Geometry.Solids;
            string open = string.Join(" ", scene.Marks
                .Where(mark => mark.Kind == "PocketOpen" && mark.Id.IndexOf(':') < 0).Select(mark => mark.Id));
            Assert.That(open, Is.EqualTo((string)expected["openPockets"]));
            AssertRows("beacons", scene.Beacons.Select(b => new object[] { b.Id, b.Position.x, b.Position.y }), expected["beacons"]);
            Assert.That(solids.Count, Is.EqualTo((int)expected["solidCount"]));
            string ids = string.Join(";", solids.Select(s => $"{s.Id}|{s.Kind}|{(s.IsCircle ? "circle" : "box")}"));
            Assert.That(Fnv(ids), Is.EqualTo((uint)expected["solidIds"]));
            double sum = solids.Sum(s =>
                s.Center.x + 2.0 * s.Center.y + 3.0 * (s.IsCircle ? s.Radius : (double)s.Size.x + s.Size.y) + s.RotationDegrees);
            Assert.That(sum, Is.EqualTo((double)expected["solidSum"]).Within(0.05));
            AssertRows("nodes", scene.Nodes.Select(NodeRow), expected["nodes"]);
            AssertRows(
                "creatures",
                scene.Creatures.Select(c => new object[] { c.Id, c.SpeciesId, c.Position.x, c.Position.y, c.Count }),
                expected["creatures"]);
            AssertRows("hazards", scene.Hazards.Select(HazardRow), expected["hazards"]);
            AssertRows(
                "caches",
                scene.Caches.Select(c => new object[] { c.Id, c.Position.x, c.Position.y, c.Amount, c.HoldSeconds }),
                expected["caches"]);
            AssertRows(
                "sights",
                scene.Marks.Where(mark => mark.Id.EndsWith(":MN", StringComparison.Ordinal)).Select(m =>
                    new object[] { m.Id, m.Kind, m.Position.x, m.Position.y, m.Size.x, m.Size.y, m.RotationDegrees, m.Height }),
                expected["sights"]);
        }

        private static object[] NodeRow(MapNode node)
        {
            string loot = string.Join("+", node.Loot.Select(item => $"{item.ItemId}x{item.Quantity}"));
            return node.Id.StartsWith("BOX-", StringComparison.Ordinal) || node.Id.StartsWith(GameIds.Boss, StringComparison.Ordinal)
                ? new object[] { node.Id, node.Definition.Id, node.Position.x, node.Position.y, loot }
                : new object[] { node.Id, node.Definition.Id, node.Position.x, node.Position.y, node.Durability, loot };
        }

        private static object[] HazardRow(HazardSite hazard)
        {
            return new object[]
            {
                hazard.Id, hazard.ProfileId, hazard.Start.x, hazard.Start.y, hazard.End.x, hazard.End.y, hazard.PhaseOffset
            };
        }

        private static object[] SolidRow(MapSolid solid)
        {
            return solid.IsCircle
                ? new object[] { solid.Id, solid.Kind, "C", solid.Center.x, solid.Center.y, solid.Radius, solid.Height }
                : new object[]
                {
                    solid.Id, solid.Kind, "B", solid.Center.x, solid.Center.y, solid.Size.x, solid.Size.y,
                    solid.RotationDegrees, solid.Height
                };
        }

        private static JArray SplitRows(JToken rows)
        {
            return new JArray(rows.Select(row => new JArray(((string)row).Split('|'))));
        }

        private static void AssertRows(string what, IEnumerable<object[]> actual, JToken expected)
        {
            List<object[]> rows = actual.ToList();
            int count = Math.Min(rows.Count, expected.Count());
            for (int i = 0; i < count; i++)
            {
                object[] row = rows[i];
                var recorded = (JArray)expected[i];
                Assert.That(row.Length, Is.EqualTo(recorded.Count), $"{what}[{i}]");
                for (int j = 0; j < row.Length; j++)
                {
                    string context = $"{what}[{i}][{j}] of {row[0]}, recorded {recorded.ToString(Newtonsoft.Json.Formatting.None)}";
                    if (row[j] is string || row[j] == null)
                    {
                        Assert.That(row[j], Is.EqualTo((string)recorded[j]), context);
                    }
                    else
                    {
                        double value = Convert.ToDouble(row[j], CultureInfo.InvariantCulture);
                        double wanted = double.Parse((string)recorded[j], CultureInfo.InvariantCulture);
                        Assert.That(value, Is.EqualTo(wanted).Within(Tolerance), context);
                    }
                }
            }

            Assert.That(rows.Count, Is.EqualTo(expected.Count()), what);
        }

        private static uint Fnv(string text)
        {
            uint hash = 0x811C9DC5;
            foreach (char c in text)
            {
                hash = unchecked((hash ^ c) * 0x01000193);
            }

            return hash;
        }
    }
}
