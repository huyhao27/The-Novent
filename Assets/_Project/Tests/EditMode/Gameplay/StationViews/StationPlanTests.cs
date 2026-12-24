using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class StationPlanTests
    {
        private StationRig _rig;

        private static IEnumerable<StationSpawn> Spawns => (StationSpawn[])Enum.GetValues(typeof(StationSpawn));

        [SetUp]
        public void SetUp()
        {
            _rig = new StationRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void Spots_AreExactlyTheRoomsOfTheTablesPlusTheOnesThatAlwaysWork()
        {
            var expected = new List<string> { StationRooms.CryoPods, StationRooms.Airlock, StationRooms.Storage };
            foreach (var room in StationRig.Content.Rooms.All)
            {
                expected.Add(room.Id);
            }

            var found = new List<string>();
            foreach (var spot in _rig.Plan.Spots)
            {
                found.Add(spot.RoomId);
            }

            Assert.That(found, Is.EquivalentTo(expected));
        }

        [Test]
        public void Spots_LieInTheirOwnRoom()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                Assert.That(_rig.Plan.RoomAt(spot.Position), Is.EqualTo(spot.RoomId));
                Assert.That(_rig.Plan.Space(spot.RoomId).Outline.Contains(spot.SparkPosition), spot.RoomId);
            }
        }

        [TestCaseSource(nameof(Spawns))]
        public void Spawn_Always_IsFreeAndOnTheFloor(StationSpawn spawn)
        {
            var pose = _rig.Plan.Spawn(spawn);

            Assert.That(_rig.Plan.Geometry.IsFree(pose.Position, _rig.Numbers.BodyRadius));
            Assert.That(_rig.Plan.IsOnFloor(pose.Position));
            Assert.That(pose.Facing.magnitude, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Residents_StandInTheirRoomClearOfFurniture()
        {
            foreach (var resident in _rig.Plan.Residents)
            {
                var position = _rig.Plan.Space(resident.RoomId).Outline.ToPlane(resident.Position);
                Assert.That(_rig.Plan.Geometry.IsFree(position, 0.25f), resident.VisualId);
                Assert.That(StationRig.Content.Milestones.TryGet(resident.MilestoneId, out _), resident.MilestoneId);
            }
        }

        [Test]
        public void Furniture_Always_StandsOnItsOwnFloor()
        {
            foreach (var space in _rig.Plan.Spaces)
            {
                foreach (var item in space.Furniture)
                {
                    Assert.That(space.Outline.Contains(item.Solid.Center), item.Solid.Id);
                }
            }
        }

        [Test]
        public void Walls_NoWayOut_LeavesNoReachableGroundOutside()
        {
            var ways = _rig.WaysTo(_rig.Plan.Spawn(StationSpawn.Bed).Position);
            var bounds = _rig.Plan.Geometry.Bounds;
            for (var x = bounds.xMin; x <= bounds.xMax; x += 0.5f)
            {
                for (var z = bounds.yMin; z <= bounds.yMax; z += 0.5f)
                {
                    var point = new Vector2(x, z);
                    if (!_rig.Plan.IsOnFloor(point) && _rig.Plan.Geometry.IsFree(point, _rig.Numbers.BodyRadius))
                    {
                        // Close to a wall the pathfinder snaps to the floor inside.
                        Assert.That(IsNearFloor(point) || float.IsInfinity(ways.DistanceFrom(point)),
                            $"{point} is outside but can be walked to.");
                    }
                }
            }
        }

        [Test]
        public void Walls_ThatHideFloor_AreLow()
        {
            var settings = new StationLayoutSettings();
            foreach (var space in _rig.Plan.Spaces)
            {
                foreach (var wall in space.Walls)
                {
                    var behind = wall.Center + IsoView.PlaneAway;
                    if (_rig.Plan.IsOnFloor(behind))
                    {
                        Assert.That(wall.Height, Is.EqualTo(settings.LowWallHeight), wall.Id);
                    }
                }
            }
        }

        [Test]
        public void Doors_EveryRoom_IsWideEnoughForTwo()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                // A door at a cut corner is two gaps that meet.
                var width = 0f;
                foreach (var opening in _rig.Plan.Space(spot.RoomId).Openings)
                {
                    width += opening.Width;
                }
                Assert.That(width, Is.GreaterThan(_rig.Numbers.BodyRadius * 4f), spot.RoomId);
            }
        }

        [Test]
        public void Kinds_OfEverySolid_HaveAColour()
        {
            var look = new StationViewsSettings();
            foreach (MapSolid solid in _rig.Plan.Geometry.Solids)
            {
                Assert.That(look.StyleOf(solid.Kind), Is.Not.Null, solid.Kind);
            }
        }

        [Test]
        public void Space_UnknownId_Throws()
        {
            Assert.Throws<ArgumentException>(() => _rig.Plan.Space("KH99"));
        }

        [Test]
        public void Texts_OfEveryRoomAndPerson_Exist()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                Assert.That(StationRig.Texts.Has("stationviews.name." + spot.RoomId), spot.RoomId);
                Assert.That(StationRig.Texts.Has("stationviews.use." + spot.RoomId), spot.RoomId);
                Assert.That(StationRig.Texts.Has("stationviews.repair." + spot.RoomId), spot.RoomId);
            }
            foreach (var resident in _rig.Plan.Residents)
            {
                Assert.That(StationRig.Texts.Has(resident.NameKey), resident.NameKey);
            }
        }

        private bool IsNearFloor(Vector2 point)
        {
            const float reach = 1.5f;
            for (var i = 0; i < 16; i++)
            {
                var angle = i * Mathf.PI / 8f;
                if (_rig.Plan.IsOnFloor(point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
