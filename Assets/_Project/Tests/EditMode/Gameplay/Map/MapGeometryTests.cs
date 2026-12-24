using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    public class MapGeometryTests
    {
        private const float Body = 0.4f;
        private const float Corner = 0.25f;

        private static readonly Rect s_bounds = new(0f, 0f, 40f, 40f);

        private static MapGeometry Space(params MapSolid[] solids)
        {
            return new MapGeometry(solids, s_bounds);
        }

        private static MapSolid Wall(string id, float x, float z, float width, float depth, float rotation = 0f)
        {
            return MapSolid.Box(id, "Wreck", new Vector2(x, z), new Vector2(width, depth), rotation, 1f);
        }

        private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance = 2e-3f, string message = null)
        {
            Assert.That(Vector2.Distance(expected, actual), Is.LessThan(tolerance), $"{message} expected {expected:F4} got {actual:F4}");
        }

        [Test]
        public void Queries_RecordedCases_MatchReference()
        {
            JObject golden = GoldenFiles.Read("geometry.json");
            var solids = new List<MapSolid>();
            foreach (JToken row in golden["solids"])
            {
                float[] v = row.ToObject<float[]>();
                string id = "s" + solids.Count;
                solids.Add(v.Length == 3
                    ? MapSolid.Circle(id, "Asteroid", new Vector2(v[0], v[1]), v[2], 1f)
                    : Wall(id, v[0], v[1], v[2], v[3], v[4]));
            }

            var space = new MapGeometry(solids, s_bounds);
            int index = 0;
            foreach (JToken row in golden["cases"])
            {
                float[] v = row.ToObject<float[]>();
                string label = $"case {index++}";
                var from = new Vector2(v[0], v[1]);
                var move = new Vector2(v[2], v[3]);

                SweepResult swept = space.Sweep(from, move, Body, Corner);
                AssertNear(new Vector2(v[4], v[5]), swept.Position, message: label + " sweep");
                Assert.That(swept.HasHit, Is.EqualTo(v[6] > 0f), label + " hit");
                AssertNear(new Vector2(v[7], v[8]), space.Slide(from, move, Body), message: label + " slide");
                Assert.That(space.HasLineOfSight(from, from + move), Is.EqualTo(v[9] > 0f), label + " sight");
                Assert.That(space.RayDistance(from, new Vector2(v[10], v[11]), 12f), Is.EqualTo(v[12]).Within(1e-3f), label + " ray");
            }
        }

        [Test]
        public void Sweep_NothingInTheWay_MovesFully()
        {
            SweepResult result = Space().Sweep(new Vector2(5f, 5f), new Vector2(3f, 1f), Body, Corner);

            AssertNear(new Vector2(8f, 6f), result.Position);
            Assert.That(result.HasHit, Is.False);
        }

        [Test]
        public void Sweep_FastBodyAgainstThinWall_DoesNotPassThrough()
        {
            MapGeometry space = Space(Wall("w", 10f, 5f, 0.2f, 10f));

            SweepResult result = space.Sweep(new Vector2(5f, 5f), new Vector2(20f, 0f), Body, Corner);

            Assert.That(result.Position.x, Is.EqualTo(10f - 0.1f - Body).Within(1e-3f));
            Assert.That(result.SolidId, Is.EqualTo("w"));
            AssertNear(Vector2.left, result.Normal);
        }

        [Test]
        public void Sweep_DiagonalIntoWall_SlidesAlongIt()
        {
            MapGeometry space = Space(Wall("w", 10f, 10f, 1f, 20f));

            SweepResult result = space.Sweep(new Vector2(9f, 5f), new Vector2(2f, 2f), Body, Corner);

            Assert.That(result.Position.x, Is.EqualTo(9.1f).Within(1e-3f));
            Assert.That(result.Position.y, Is.EqualTo(7f).Within(1e-3f));
            AssertNear(new Vector2(0f, 6f), result.ClipVelocity(new Vector2(6f, 6f)));
        }

        [Test]
        public void Sweep_CornerClippedALittle_RoundsItWithoutAHit()
        {
            MapGeometry space = Space(Wall("w", 10f, 5f, 2f, 2f));

            SweepResult result = space.Sweep(new Vector2(8f, 6.2f), new Vector2(4f, 0f), Body, Corner);

            Assert.That(result.HasHit, Is.False);
            Assert.That(result.Position.x, Is.EqualTo(12f).Within(1e-2f));
        }

        [Test]
        public void Sweep_CornerCorrectionOff_HitsTheCorner()
        {
            MapGeometry space = Space(Wall("w", 10f, 5f, 2f, 2f));

            Assert.That(space.Sweep(new Vector2(8f, 6.2f), new Vector2(4f, 0f), Body, 0f).HasHit, Is.True);
        }

        [Test]
        public void Sweep_IntoBounds_NamesTheEdge()
        {
            SweepResult result = Space().Sweep(new Vector2(39f, 5f), new Vector2(3f, 0f), Body, Corner);

            Assert.That(result.SolidId, Is.EqualTo("bounds:E"));
            Assert.That(result.Position.x, Is.EqualTo(39.6f).Within(1e-3f));
        }

        [Test]
        public void ClipVelocity_WedgedBetweenTwoWalls_Stops()
        {
            MapGeometry space = Space(Wall("a", 10f, 5f, 1f, 10f), Wall("b", 5f, 10f, 10f, 1f));

            SweepResult result = space.Sweep(new Vector2(8.5f, 8.5f), new Vector2(3f, 3f), Body, Corner);

            Assert.That(result.ClipVelocity(new Vector2(4f, 4f)).magnitude, Is.LessThan(1e-3f));
        }

        [Test]
        public void Queries_DoorOpened_LetThrough()
        {
            MapSolid door = Wall("D1", 10f, 5f, 1f, 10f);
            MapGeometry space = Space(door);
            var from = new Vector2(8f, 5f);
            var to = new Vector2(12f, 5f);
            Assert.That(space.HasLineOfSight(from, to), Is.False);
            Assert.That(space.RayDistance(from, Vector2.right, 10f), Is.EqualTo(1.5f).Within(1e-4f));

            door.IsBlocking = false;

            Assert.That(space.HasLineOfSight(from, to), Is.True);
            Assert.That(space.RayDistance(from, Vector2.right, 10f), Is.EqualTo(10f));
            Assert.That(space.IsFree(new Vector2(10f, 5f), Body), Is.True);
            AssertNear(to, space.Sweep(from, to - from, Body, Corner).Position);
        }

        [Test]
        public void HasLineOfSight_InvisibleBlocker_DoesNotHide()
        {
            MapGeometry space = Space(MapSolid.Box("rim", "Invisible", new Vector2(10f, 5f), new Vector2(1f, 10f), 0f, 0f));

            Assert.That(space.HasLineOfSight(new Vector2(8f, 5f), new Vector2(12f, 5f)), Is.True);
            Assert.That(space.IsFree(new Vector2(10f, 5f), Body), Is.False);
        }

        [Test]
        public void NearestFree_InsideSolid_FindsTheClosestRoom()
        {
            MapGeometry space = Space(MapSolid.Circle("rock", "Asteroid", new Vector2(10f, 10f), 2f, 1f));

            Vector2 free = space.NearestFree(new Vector2(11.5f, 10f), Body);

            Assert.That(space.IsFree(free, Body), Is.True);
            Assert.That(Vector2.Distance(free, new Vector2(11.5f, 10f)), Is.LessThanOrEqualTo(1.21f));
        }

        [Test]
        public void NearestFree_AlreadyFree_ReturnsThePosition()
        {
            Assert.That(Space().NearestFree(new Vector2(5f, 5f), Body), Is.EqualTo(new Vector2(5f, 5f)));
        }

        [Test]
        public void Slide_AgainstOutline_StaysInsideWhileSweepMayLeave()
        {
            var outline = new MapOutline(new[] { new Vector2(10f, 10f), new Vector2(30f, 10f), new Vector2(30f, 30f), new Vector2(10f, 30f) });
            var space = new MapGeometry(Array.Empty<MapSolid>(), s_bounds, outline);
            var from = new Vector2(29f, 20f);

            Assert.That(space.Slide(from, new Vector2(4f, 0f), Body).x, Is.LessThanOrEqualTo(30f));
            Assert.That(space.Sweep(from, new Vector2(4f, 0f), Body, Corner).Position.x, Is.EqualTo(33f).Within(1e-3f));
        }

        [Test]
        public void Queries_ManySolids_AgreeWithCheckingEachOne()
        {
            var random = new System.Random(5);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);
            var solids = new List<MapSolid>();
            for (int i = 0; i < 300; i++)
            {
                var center = new Vector2(Next(-60f, 60f), Next(-60f, 60f));
                solids.Add(i % 2 == 0
                    ? MapSolid.Circle("c" + i, "Asteroid", center, Next(0.3f, 2f), 1f)
                    : Wall("b" + i, center.x, center.y, Next(0.5f, 12f), Next(0.5f, 3f), Next(-180f, 180f)));
            }

            var space = new MapGeometry(solids, new Rect(-60f, -60f, 120f, 120f));
            for (int i = 0; i < 400; i++)
            {
                var from = new Vector2(Next(-59f, 59f), Next(-59f, 59f));
                var to = new Vector2(Next(-59f, 59f), Next(-59f, 59f));
                Vector2 direction = (to - from).normalized;
                bool isFree = true;
                bool isClear = true;
                double ray = 30;
                foreach (MapSolid solid in solids)
                {
                    SolidShape shape = SolidShape.Of(solid);
                    isFree &= !shape.TryContact(from.x, from.y, Body, out _);
                    isClear &= !shape.CrossesSegment(from.x, from.y, to.x, to.y);
                    if (shape.TryRay(from.x, from.y, direction.x, direction.y, out double distance))
                    {
                        ray = Math.Min(ray, distance);
                    }
                }

                Assert.That(space.IsFree(from, Body), Is.EqualTo(isFree), $"free {i}");
                Assert.That(space.HasLineOfSight(from, to), Is.EqualTo(isClear), $"sight {i}");
                Assert.That(space.RayDistance(from, direction, 30f), Is.EqualTo(ray).Within(1e-4), $"ray {i}");
            }
        }

        [Test]
        public void Queries_ManySolids_DoNotAllocate()
        {
            MapGeometry space = Space(Wall("w", 10f, 5f, 1f, 10f, 20f), MapSolid.Circle("c", "Asteroid", new Vector2(8f, 8f), 1f, 1f));
            var from = new Vector2(8.5f, 5f);
            RunQueries(space, from);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                RunQueries(space, from);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        private static void RunQueries(MapGeometry space, Vector2 from)
        {
            space.Sweep(from, new Vector2(2f, 1f), Body, Corner);
            space.Slide(from, new Vector2(2f, 1f), Body);
            space.NearestFree(new Vector2(8f, 8f), Body);
            space.HasLineOfSight(from, new Vector2(30f, 30f));
            space.RayDistance(from, Vector2.right, 30f);
        }
    }
}
