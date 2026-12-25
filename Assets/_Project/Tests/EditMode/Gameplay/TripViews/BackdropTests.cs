using NUnit.Framework;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.TripViews;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class BackdropTests
    {
        private const float Tolerance = 1e-3f;
        private const float CellSize = 5f;

        private static readonly LayerNumbers s_numbers = new LayerNumbers { MinHeight = -5f, MaxHeight = -4f };

        [Test]
        public void Anchored_CameraOnThePlace_ShowsItThere()
        {
            var place = new Vector2(120f, -8f);

            Assert.That(ParallaxMath.Anchored(place, place, 0.4f), Is.EqualTo(place));
        }

        [Test]
        public void ToPlane_CameraMoves_LayerSlidesSlower()
        {
            var before = ParallaxMath.ToPlane(Vector2.zero, Vector2.zero, 0.4f);
            var after = ParallaxMath.ToPlane(Vector2.zero, new Vector2(10f, 0f), 0.4f);

            // Relative to the camera the piece moved 4 u while the map moved 10.
            Assert.That(after.x - before.x - 10f, Is.EqualTo(-4f).Within(Tolerance));
        }

        [Test]
        public void Behind_AnyHeightAndDepth_StaysOnTheSameScreenSpot()
        {
            var plane = new Vector2(7f, 3f);

            var place = ParallaxMath.Behind(plane, -9f, 30f);

            var expected = IsoView.ToScreen(plane);
            var actual = IsoView.ToScreen(new Vector2(place.x, place.z), place.y);
            Assert.That((actual - expected).magnitude, Is.LessThan(Tolerance));
        }

        [Test]
        public void TryOf_SameCell_AlwaysTheSamePiece()
        {
            var layer = new BackdropSettings().Layers[0];
            var cell = new Vector2Int(4, -7);

            var first = ParallaxPiece.TryOf(layer, s_numbers, 0, cell, CellSize, 1f, 1f, out var a);
            var second = ParallaxPiece.TryOf(layer, s_numbers, 0, cell, CellSize, 1f, 1f, out var b);

            Assert.That(first && second, Is.True);
            Assert.That(b, Is.EqualTo(a));
            Assert.That(a.Position.x, Is.InRange(4f * CellSize, 5f * CellSize));
            Assert.That(a.Position.y, Is.InRange(-7f * CellSize, -6f * CellSize));
        }

        [Test]
        public void TryOf_ManyCells_FillsAboutTheDensity()
        {
            var layer = new BackdropSettings().Layers[1];
            var filled = 0;
            for (var x = 0; x < 50; x++)
            {
                for (var y = 0; y < 50; y++)
                {
                    filled += ParallaxPiece.TryOf(layer, s_numbers, 1, new Vector2Int(x, y), CellSize, 0.4f, 1f, out _) ? 1 : 0;
                }
            }

            Assert.That(filled / 2500f, Is.EqualTo(0.4f).Within(0.04f));
        }

        [Test]
        public void Contains_TallScreenOffsets_UsesTheTurnedView()
        {
            var window = new ViewWindow(Vector2.zero, new Vector2(11f, 6.5f), 0f);

            Assert.That(window.Contains(IsoView.PlaneRight * 10.9f), Is.True);
            Assert.That(window.Contains(IsoView.PlaneRight * 11.1f), Is.False);
            // Up the screen the plane is foreshortened, so more of it fits.
            Assert.That(window.Contains(IsoView.PlaneAway * 9f), Is.True);
            Assert.That(window.Contains(IsoView.PlaneAway * 9.4f), Is.False);
        }
    }
}
