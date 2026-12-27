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
        public void Spots_LieInTheirOwnRoomOrAtItsDoor()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                if (spot.RoomId == GameIds.RoomPort)
                {
                    // The port is opened from the way in.
                    Assert.That(_rig.Plan.RoomAt(spot.Position), Is.Null);
                    Assert.That(_rig.Plan.IsOnFloor(spot.Position));
                    Assert.That(Distance(spot.Position, _rig.Plan.Space(spot.RoomId).Outline), Is.LessThan(_rig.Plan.InteractRange));
                    continue;
                }
                Assert.That(_rig.Plan.RoomAt(spot.Position), Is.EqualTo(spot.RoomId));
            }
        }

        // The pictures and lamps of the station are laid out on this grid.
        [TestCase(StationLayoutSettings.Hub, -8.15f, -2.55f, 1.35f, 6.95f)]
        [TestCase(StationRooms.CryoPods, -7.7f, 7.7f, -3.8f, 11.8f)]
        [TestCase(StationRooms.Airlock, 2.85f, 2.55f, 6.35f, 5.45f)]
        [TestCase(StationRooms.Storage, 2.85f, -1.5f, 6.2f, 1.5f)]
        [TestCase(GameIds.RoomMooring, -7.85f, -7.85f, -3.8f, -4.1f)]
        [TestCase(GameIds.RoomWorkshop, -2.85f, 7.85f, 0.9f, 11.95f)]
        [TestCase(GameIds.RoomComms, -2.85f, -7.7f, 1.2f, -3.45f)]
        [TestCase(GameIds.RoomEngine, -14.5f, -1.8f, -9.5f, 3.3f)]
        [TestCase(GameIds.RoomPort, 1.837f, -12.755f, 12.327f, -2.008f)]
        public void Floors_LieWhereThePicturesShowThem(string spaceId, float minX, float minZ, float maxX, float maxZ)
        {
            var points = _rig.Plan.Space(spaceId).Outline.Points;
            var min = points[0];
            var max = points[0];
            foreach (var point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Assert.That(points, Has.Length.EqualTo(8));
            Assert.That(Vector2.Distance(min, new Vector2(minX, minZ)), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(max, new Vector2(maxX, maxZ)), Is.LessThan(0.001f));
        }

        [Test]
        public void Rims_OfEveryRoom_AreConvexAndHoldTheirFloor()
        {
            foreach (var space in _rig.Plan.Spaces)
            {
                if (space.Rim == null)
                {
                    Assert.That(space.Id, Does.StartWith("way-"));
                    continue;
                }
                var middle = Vector2.zero;
                foreach (var corner in space.Rim.Points)
                {
                    middle += corner / space.Rim.Points.Length;
                }
                Assert.That(space.Rim.Contains(middle), space.Id);
                foreach (var corner in space.Outline.Points)
                {
                    Assert.That(space.Rim.Contains(corner), space.Id);
                }
            }
        }

        [Test]
        public void RoomAt_OutsideEveryRoom_IsNull()
        {
            Assert.That(_rig.Plan.RoomAt(new Vector2(-3.4f, 0f)), Is.Null);
            Assert.That(_rig.Plan.RoomAt(new Vector2(-0.85f, 6.5f)), Is.Null);
            Assert.That(_rig.Plan.RoomAt(new Vector2(-0.85f, 7.6f)), Is.EqualTo(GameIds.RoomWorkshop));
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
        public void Residents_BothPlaces_AreInTheirRoomClearOfFurniture()
        {
            foreach (var resident in _rig.Plan.Residents)
            {
                var plan = resident.Plan;
                Assert.That(_rig.Plan.RoomAt(plan.Post), Is.EqualTo(plan.RoomId));
                Assert.That(_rig.Plan.RoomAt(plan.Bunk), Is.EqualTo(StationRooms.CryoPods));
                Assert.That(_rig.Plan.Geometry.IsFree(plan.Post, 0.25f), plan.Id);
                Assert.That(_rig.Plan.Geometry.IsFree(plan.Bunk, 0.25f), plan.Id);
                Assert.That(StationRig.Content.Milestones.TryGet(plan.MilestoneId, out _), plan.MilestoneId);
            }
        }

        [Test]
        public void Furniture_Always_StandsWithinItsOwnWalls()
        {
            foreach (var space in _rig.Plan.Spaces)
            {
                foreach (var item in space.Furniture)
                {
                    Assert.That(space.Rim.Contains(item.Solid.Center), item.Solid.Id);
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
        public void Doors_EveryRoom_LeaveRoomBesideTheBody()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                // A door at a cut corner is two gaps that meet.
                var width = 0f;
                foreach (var opening in _rig.Plan.Space(spot.RoomId).Openings)
                {
                    width += opening.Width;
                }
                Assert.That(width, Is.GreaterThan(_rig.Numbers.BodyRadius * 2f + 0.3f), spot.RoomId);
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
            foreach (var item in new StationLayoutSettings().Furniture)
            {
                Assert.That(look.StyleOf(item.Kind), Is.Not.Null, item.Kind);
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
            Assert.That(StationRig.Texts.Has("stationviews.talk"));
            foreach (var resident in _rig.Plan.Residents)
            {
                Assert.That(StationRig.Texts.Has(resident.Plan.NameKey), resident.Plan.NameKey);
            }
        }

        private static float Distance(Vector2 point, SpaceOutline outline)
        {
            var nearest = float.PositiveInfinity;
            for (var i = 0; i < outline.Points.Length; i++)
            {
                var from = outline.Points[i];
                var edge = outline.Points[(i + 1) % outline.Points.Length] - from;
                var along = Mathf.Clamp01(Vector2.Dot(point - from, edge) / edge.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector2.Distance(point, from + edge * along));
            }
            return nearest;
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
