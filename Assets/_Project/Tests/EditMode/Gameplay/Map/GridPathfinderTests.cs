using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    public sealed class GridPathfinderTests
    {
        private const float Radius = 0.4f;
        private static readonly Rect s_room = Rect.MinMaxRect(0f, 0f, 20f, 10f);

        [Test]
        public void TryGetPath_WallWithGap_GoesThroughGapWithoutTouching()
        {
            MapGeometry room = Room(Wall("low", 0f, 7f), Wall("high", 9f, 10f));
            var finder = new GridPathfinder(room, Radius);
            var path = new List<Vector2>();
            var start = new Vector2(3f, 2f);
            var target = new Vector2(17f, 2f);

            Assert.That(finder.SetTarget(target), Is.True);
            Assert.That(finder.TryGetPath(start, path), Is.True);

            Assert.That(path[path.Count - 1], Is.EqualTo(target));
            Vector2 from = start;
            foreach (Vector2 point in path)
            {
                Assert.That(room.HasLineOfSight(from, point), Is.True, $"{from} to {point}");
                from = point;
            }

            Assert.That(finder.DistanceFrom(start), Is.GreaterThan(17f).And.LessThan(22f));
        }

        [Test]
        public void TryGetDirection_FollowedStepByStep_ArrivesAtTarget()
        {
            MapGeometry room = Room(Wall("low", 0f, 7f), Wall("high", 9f, 10f));
            var finder = new GridPathfinder(room, Radius);
            var target = new Vector2(17f, 2f);
            finder.SetTarget(target);
            var position = new Vector2(3f, 2f);

            for (int i = 0; i < 400 && finder.TryGetDirection(position, out Vector2 direction); i++)
            {
                Assert.That(direction.magnitude, Is.EqualTo(1f).Within(0.001f));
                position += direction * 0.1f;
                Assert.That(room.IsFree(position, Radius - 0.15f), Is.True, $"{position}");
            }

            Assert.That((position - target).magnitude, Is.LessThan(1f));
        }

        [Test]
        public void SetTarget_BehindClosedWall_HasNoWay()
        {
            var finder = new GridPathfinder(Room(Wall("full", 0f, 10f)), Radius);
            var path = new List<Vector2>();
            finder.SetTarget(new Vector2(17f, 5f));

            Assert.That(float.IsInfinity(finder.DistanceFrom(new Vector2(3f, 5f))), Is.True);
            Assert.That(finder.TryGetDirection(new Vector2(3f, 5f), out _), Is.False);
            Assert.That(finder.TryGetPath(new Vector2(3f, 5f), path), Is.False);
        }

        [Test]
        public void Constructor_DoorOpenedBefore_LeadsThrough()
        {
            MapSolid door = Wall("door", 0f, 10f);
            MapGeometry room = Room(door);
            door.IsBlocking = false;
            var finder = new GridPathfinder(room, Radius);
            finder.SetTarget(new Vector2(17f, 5f));

            Assert.That(finder.DistanceFrom(new Vector2(3f, 5f)), Is.EqualTo(14f).Within(1f));
        }

        [Test]
        public void Flood_GapNarrowerThanBody_DoesNotPass()
        {
            var grid = new WalkGrid(0, 0, 20, 10, 0.5, 1);
            grid.Block(SolidShape.Box(10, 3.5, 1, 7, 0));
            grid.Block(SolidShape.Box(10, 9.25, 1, 1.5, 0));

            bool[] reached = grid.Flood(3, 5);

            Assert.That(reached[grid.RowOf(5) * grid.Columns + grid.ColumnOf(5)], Is.True);
            Assert.That(reached[grid.RowOf(5) * grid.Columns + grid.ColumnOf(17)], Is.False);
        }

        [Test]
        public void MapOutline_ConcaveShape_KnowsInsideAndNearestEdge()
        {
            var outline = new MapOutline(new[]
            {
                new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f), new Vector2(5f, 4f), new Vector2(0f, 10f)
            });

            Assert.That(outline.Contains(new Vector2(5f, 3f)), Is.True);
            Assert.That(outline.Contains(new Vector2(5f, 8f)), Is.False);
            Assert.That(outline.Nearest(3, 1, out double x, out double z), Is.EqualTo(1).Within(1e-9));
            Assert.That(Math.Abs(x - 3) + Math.Abs(z), Is.LessThan(1e-9));
        }

        [Test]
        public void GapTo_TurnedPiecesLaidEdgeToEdge_IsZero()
        {
            for (int degrees = 1; degrees < 360; degrees++)
            {
                double angle = degrees * Math.PI / 180;
                SolidShape left = SolidShape.Box(300, 100, 8, 3, degrees);
                SolidShape right = SolidShape.Box(300 + 9 * Math.Cos(angle), 100 + 9 * Math.Sin(angle), 10, 3, degrees);

                Assert.That(left.GapTo(right), Is.EqualTo(0), $"{degrees} degrees");
            }
        }

        private static MapGeometry Room(params MapSolid[] solids)
        {
            return new MapGeometry(solids, s_room);
        }

        private static MapSolid Wall(string id, float from, float to)
        {
            return MapSolid.Box(id, "Wall", new Vector2(10f, (from + to) / 2f), new Vector2(1f, to - from), 0f, 2f);
        }
    }
}
