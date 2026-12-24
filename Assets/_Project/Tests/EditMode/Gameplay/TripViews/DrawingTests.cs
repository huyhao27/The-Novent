using System.Collections.Generic;
using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class DrawingTests
    {
        private const float Tolerance = 1e-3f;

        private readonly Vector2[] _buffer = new Vector2[OutlineMath.MaxPoints];

        [Test]
        public void Circle_AllPoints_LieOnTheRadius()
        {
            var center = new Vector2(3f, -2f);

            var count = OutlineMath.Circle(_buffer, center, 2.5f);

            for (var i = 0; i < count; i++)
            {
                Assert.That((_buffer[i] - center).magnitude, Is.EqualTo(2.5f).Within(Tolerance));
            }
        }

        [TestCase(1f)]
        [TestCase(90f)]
        [TestCase(360f)]
        public void Cone_AnyAngle_FitsTheBufferAndSpansTheAngle(float angle)
        {
            var count = OutlineMath.Cone(_buffer, Vector2.zero, Vector2.up, 4f, angle);

            Assert.That(count, Is.LessThanOrEqualTo(OutlineMath.MaxPoints));
            Assert.That(_buffer[0], Is.EqualTo(Vector2.zero));
            Assert.That(Vector2.Angle(_buffer[1], Vector2.up), Is.EqualTo(angle / 2f).Within(0.1f));
            Assert.That(Vector2.Angle(_buffer[count - 1], Vector2.up), Is.EqualTo(angle / 2f).Within(0.1f));
        }

        [Test]
        public void Strip_Width_IsMeasuredAcross()
        {
            OutlineMath.Strip(_buffer, Vector2.zero, new Vector2(5f, 0f), 2f);

            Assert.That((_buffer[0] - _buffer[3]).magnitude, Is.EqualTo(2f).Within(Tolerance));
            Assert.That((_buffer[0] - _buffer[1]).magnitude, Is.EqualTo(5f).Within(Tolerance));
        }

        [Test]
        public void AddRing_Mesh_HasMatchingLists()
        {
            var shapes = new ShapeBatch();

            shapes.AddTopRing(Vector2.zero, 1f, 0.1f, Color.white);
            shapes.AddGlow(Vector3.zero, 1f, Color.white);
            shapes.AddTopArc(Vector2.zero, 1f, 0.01f, 0.1f, Color.white);

            Assert.That(shapes.Colors, Has.Count.EqualTo(shapes.Vertices.Count));
            Assert.That(shapes.Triangles.Count % 3, Is.EqualTo(0));
            Assert.That(shapes.Triangles, Has.All.InRange(0, shapes.Vertices.Count - 1));
        }

        [Test]
        public void Sparks_MoreThanFit_KeepTheNewest()
        {
            var sparks = new SparkField();

            sparks.Burst(Vector3.zero, SparkField.Capacity + 100, 1f, 0.1f, 1f, Color.white);

            Assert.That(sparks.AliveCount, Is.EqualTo(SparkField.Capacity));
            sparks.Step(1.1f);
            Assert.That(sparks.AliveCount, Is.EqualTo(0));
        }

        [Test]
        public void LiveViews_IdNoLongerDrawn_IsReleasedOnce()
        {
            var released = new List<string>();
            var made = 0;
            var views = new LiveViews<string, string>(id => $"{id}{++made}", released.Add);

            Draw(views, "a", "b");
            Draw(views, "b");
            Draw(views, "b");

            Assert.That(released, Is.EqualTo(new[] { "a1" }));
            Assert.That(made, Is.EqualTo(2));
            Draw(views, "a", "b");
            Assert.That(made, Is.EqualTo(3));
        }

        private static void Draw(LiveViews<string, string> views, params string[] ids)
        {
            views.Begin();
            foreach (var id in ids)
            {
                views.Use(id);
            }
            views.End();
        }
    }
}
