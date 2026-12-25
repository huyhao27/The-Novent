using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class CameraLimitsTests
    {
        private readonly CombatViewSettings _settings = new();

        [Test]
        public void Of_Cinder_StaysInsideTheWalls()
        {
            var limits = CameraLimits.Of(Scene(SceneIds.Cinder, new Rect(0f, 0f, 64f, 24f)), _settings);

            Assert.That(limits, Is.EqualTo(Rect.MinMaxRect(3f, 3f, 61f, 21f)));
        }

        [Test]
        public void Of_Belt_StopsWestOfTheAirlockOnly()
        {
            var limits = CameraLimits.Of(Scene(SceneIds.Belt, Rect.MinMaxRect(-10f, -90f, 500f, 170f)), _settings);

            Assert.That(limits, Is.EqualTo(Rect.MinMaxRect(-2f, -90f, 500f, 170f)));
        }

        [TestCase(0f, -2f)]
        [TestCase(5f, -2f)]
        [TestCase(9f, -1f)]
        [TestCase(20f, 0f)]
        public void LeanToStation_FlyingOut_FadesAway(float distance, float expected)
        {
            Assert.That(CameraLimits.LeanToStation(distance, _settings).x, Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void AimSlide_ToolThatFitsTheScreen_NeverSlides()
        {
            var aim = Vector2.right * 20f;

            Assert.That(AimSlide.Of(aim, aim, new Vector2(11f, 6.5f), 5f, 4f), Is.EqualTo(Vector2.zero));
        }

        private static MapScene Scene(string id, Rect bounds)
        {
            return new MapScene { Id = id, Geometry = new MapGeometry(new List<MapSolid>(), bounds) };
        }
    }
}
