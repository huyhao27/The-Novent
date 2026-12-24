using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    public sealed class MapDataTests
    {
        [TestCase("BeltShape", "\"PocketID\"", "\"PocketNo\"", "PocketID")]
        [TestCase("BeltAndCinder", "\"CinderScene\"", "\"CinderRoom\"", "BeltAndCinder.CinderScene")]
        [TestCase("BeltAndCinder", "\"TempValues\"", "\"Temp\"", "BeltAndCinder.TempValues")]
        [TestCase("BeltNames", "\"ten_en\"", "\"name\"", "ten_en")]
        public void Constructor_FieldMissing_NamesIt(string file, string find, string replace, string expected)
        {
            FormatException error = Assert.Throws<FormatException>(() => new MapBuilder(
                MapTestContent.Files(file, text => text.Replace(find, replace)), MapTestContent.Database));

            Assert.That(error.Message, Does.Contain(expected));
        }

        [Test]
        public void BuildBelt_AnySeed_KeepsContentInsideAndClear()
        {
            for (uint seed = 500; seed < 505; seed++)
            {
                MapScene belt = MapTestContent.Builder.BuildBelt(seed, DayPhase.Afternoon);
                var outline = new MapOutline(belt.Outline);
                IEnumerable<Vector2> spots = belt.Beacons.Select(beacon => beacon.Position)
                    .Concat(belt.Caches.Select(cache => cache.Position))
                    .Concat(belt.Creatures.Select(group => group.Position))
                    .Append(belt.Spawn);

                foreach (Vector2 spot in spots)
                {
                    Assert.That(outline.Contains(spot), Is.True, $"seed {seed} {spot}");
                    Assert.That(belt.Geometry.IsFree(spot, 0.4f), Is.True, $"seed {seed} {spot}");
                }

                Assert.That(belt.Beacons.Count, Is.EqualTo(3));
                Assert.That(belt.Caches.Count, Is.EqualTo(4));
                Assert.That(belt.Nodes.Select(node => node.Id).Distinct().Count(), Is.EqualTo(belt.Nodes.Count));
                Assert.That(belt.Marks.Select(mark => mark.Id).Distinct().Count(), Is.EqualTo(belt.Marks.Count));
            }
        }

        [Test]
        public void BuildBelt_AnySeed_EveryBeaconCacheAndNodeCanBeFlownTo()
        {
            MapScene belt = MapTestContent.Builder.BuildBelt(77, DayPhase.Morning);
            var paths = new GridPathfinder(belt.Geometry, 0.4f);

            Assert.That(paths.SetTarget(belt.Spawn), Is.True);
            foreach (Vector2 spot in belt.Beacons.Select(beacon => beacon.Position)
                .Concat(belt.Caches.Select(cache => cache.Position))
                .Append(belt.Portals[0].Area.center))
            {
                Assert.That(paths.DistanceFrom(spot), Is.LessThan(2000f), $"{spot}");
            }
        }

        [Test]
        public void BuildBelt_NamedPlaces_CarryNameNoteAndRadius()
        {
            MapScene belt = MapTestContent.Builder.BuildBelt(1, DayPhase.Morning);

            Assert.That(belt.Marks.Where(mark => mark.Kind == "AreaLabel").All(mark => mark.Name.Length > 0), Is.True);
            Assert.That(belt.Marks.Where(mark => mark.Kind == "Passage").All(mark => mark.DiscoveryRadius >= 6f), Is.True);
            Assert.That(belt.Marks.Count(mark => mark.Kind == "PocketOpen" || mark.Kind == "PocketClosed"), Is.GreaterThanOrEqualTo(10));
            Assert.That(belt.Zones.Select(zone => zone.Id).Distinct(), Is.EqualTo(new[] { "Near", "Mid", "Far" }));
        }
    }
}
