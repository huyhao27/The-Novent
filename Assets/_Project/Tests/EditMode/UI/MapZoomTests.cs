using System.Collections.Generic;
using Novent.Gameplay.Shared.Input;
using Novent.UI.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class MapZoomTests
    {
        private static readonly Vector2 s_window = new(400f, 200f);

        private MapZoom _zoom;

        [SetUp]
        public void SetUp() => _zoom = new MapZoom();

        [Test]
        public void Zoom_AroundThePointer_KeepsWhatIsUnderIt()
        {
            var pointer = new Vector2(80f, -30f);
            _zoom.Zoom(s_window, 2f, pointer, 0f, true);

            Assert.That(_zoom.Target.Zoom, Is.EqualTo(1.5625f).Within(0.001f));
            var underPointer = (pointer - _zoom.Target.Offset) / _zoom.Target.Zoom;
            Assert.That(Vector2.Distance(underPointer, pointer), Is.LessThan(0.01f));
        }

        [Test]
        public void Zoom_BeyondTheEnds_StopsAtWholeAndFour()
        {
            _zoom.Zoom(s_window, 30f, Vector2.zero, 0f, true);
            Assert.That(_zoom.Target.Zoom, Is.EqualTo(MapZoom.MaxZoom));

            _zoom.Zoom(s_window, -30f, new Vector2(150f, 90f), 0f, true);
            Assert.That(_zoom.Target.Zoom, Is.EqualTo(1f));
            Assert.That(_zoom.Target.Offset, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Drag_FarAway_LeavesNoGapAtTheEdge()
        {
            _zoom.Zoom(s_window, 30f, Vector2.zero, 0f, true);
            _zoom.Drag(s_window, new Vector2(5000f, -5000f), 0f);

            Assert.That(_zoom.Target.Offset, Is.EqualTo(new Vector2(600f, -300f)));
        }

        [Test]
        public void CenterOn_PlaceInTheOpen_LiesInTheMiddle()
        {
            var place = new Vector2(40f, 20f);
            _zoom.Zoom(s_window, 30f, Vector2.zero, 0f, true);
            _zoom.CenterOn(s_window, place, 0f, true);

            Assert.That(_zoom.Target.Offset + place * _zoom.Target.Zoom, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void At_WhileGliding_SlowsDownIntoTheTarget()
        {
            _zoom.Zoom(s_window, 30f, Vector2.zero, 1f, false);

            Assert.That(_zoom.At(1f).Zoom, Is.EqualTo(1f));
            Assert.That(_zoom.At(1f + MapZoom.GlideSeconds / 2f).Zoom, Is.EqualTo(3.25f).Within(0.001f));
            Assert.That(_zoom.At(1f + MapZoom.GlideSeconds).Zoom, Is.EqualTo(4f).Within(0.001f));
        }

        [Test]
        public void ShowWhole_ReducedMotion_IsThereAtOnce()
        {
            _zoom.Zoom(s_window, 3f, Vector2.zero, 0f, true);
            _zoom.ShowWhole(5f, true);

            Assert.That(_zoom.At(5f).Zoom, Is.EqualTo(1f));
        }

        [Test]
        public void Landmarks_GoingOn_VisitsEveryNamedPlaceAndComesRound()
        {
            var projection = new MapProjection(1f);
            var signs = new List<MapSignModel>();
            for (var i = 0; i < 4; i++)
            {
                signs.Add(new MapSignModel { Position = new Vector2(i * 3 % 4, i), Name = i == 2 ? null : "place " + i });
            }
            var seen = new HashSet<Vector2>();
            var first = MapLandmarks.Next(signs, projection, null, 1);
            var at = first;
            for (var i = 0; i < 3; i++)
            {
                seen.Add(at.Value);
                at = MapLandmarks.Next(signs, projection, at, 1);
            }

            Assert.That(seen.Count, Is.EqualTo(3));
            Assert.That(at, Is.EqualTo(first));
            Assert.That(MapLandmarks.Next(signs, projection, null, -1),
                Is.EqualTo(MapLandmarks.Next(signs, projection, first, -1)), "Going back from the first is the last.");
            Assert.That(MapLandmarks.Next(new List<MapSignModel>(), projection, null, 1), Is.Null);
        }

        [Test]
        public void KeyRepeat_HeldKey_CountsAtOnceThenAfterTheDelay()
        {
            var repeat = new KeyRepeat();
            var times = new List<int>();
            for (var i = 0; i <= 7; i++)
            {
                if (repeat.Step(true, i * 0.1f))
                {
                    times.Add(i);
                }
            }

            Assert.That(times, Is.EqualTo(new[] { 0, 4, 6 }));
            repeat.Step(false, 0.8f);
            Assert.That(repeat.Step(true, 0.81f), Is.True);
        }
    }
}
