using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class MapDrawingTests
    {
        private static readonly Vector2[] s_corner =
        {
            new(0f, 0f), new(4f, 0f), new(4f, 1f), new(1f, 1f), new(1f, 4f), new(0f, 4f)
        };

        [TestCase(false)]
        [TestCase(true)]
        public void Triangulate_ConcaveOutline_CoversExactlyItsArea(bool isClockwise)
        {
            var points = new List<Vector2>(s_corner);
            if (isClockwise)
            {
                points.Reverse();
            }
            var triangles = new List<int>();

            MapTriangulator.Triangulate(points, triangles);

            var area = 0f;
            for (var i = 0; i < triangles.Count; i += 3)
            {
                var part = MapTriangulator.SignedArea(new[] { points[triangles[i]], points[triangles[i + 1]], points[triangles[i + 2]] });
                Assert.That(part, Is.GreaterThanOrEqualTo(0f));
                area += part;
            }
            Assert.That(area, Is.EqualTo(7f).Within(0.001f));
        }

        [Test]
        public void Triangulate_CrossedOutline_Ends()
        {
            var triangles = new List<int>();

            MapTriangulator.Triangulate(new Vector2[] { new(0f, 0f), new(2f, 2f), new(2f, 0f), new(0f, 2f) }, triangles);

            Assert.That(triangles.Count, Is.LessThanOrEqualTo(6));
        }

        [Test]
        public void Fit_Outline_FillsTheWindowAroundItsMiddle()
        {
            var scene = new MapScene { Outline = s_corner };
            var window = new Vector2(400f, 300f);

            var projection = MapProjection.Fit(scene, window, out var center);

            var largest = Vector2.zero;
            foreach (var point in s_corner)
            {
                largest = Vector2.Max(largest, Vector2.Max(projection.ToMap(point) - center, center - projection.ToMap(point)));
            }
            Assert.That(largest.x, Is.LessThanOrEqualTo(window.x * 0.5f + 0.01f));
            Assert.That(largest.y, Is.LessThanOrEqualTo(window.y * 0.5f + 0.01f));
            Assert.That(Mathf.Max(largest.x / window.x, largest.y / window.y), Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void MapMemory_PlaceWithRadius_IsKnownOnlyAfterComingNear()
        {
            var seen = new HashSet<string>();
            var memory = new MapMemory(() => seen);
            var mark = new MapMark("m", "Wreck", new Vector2(20f, 0f), Vector2.one, 0f, 1f, "Name", null, 6f);
            var scene = new MapScene { Marks = new[] { mark } };

            memory.Look(scene, Vector2.zero);
            Assert.That(memory.Knows(mark), Is.False);
            memory.Look(scene, new Vector2(15f, 0f));

            Assert.That(memory.Knows(mark), Is.True);
        }
    }
}
