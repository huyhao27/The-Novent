using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Reads the real maps, so a renamed field fails here.</summary>
    public sealed class AmbientTests
    {
        private const float Tolerance = 1e-3f;

        private readonly AmbientSettings _settings = new();
        private LayerTable _layers;
        private PocketTable _pockets;

        [OneTimeSetUp]
        public void SetUp()
        {
            var maps = ProjectContent.Read("Maps", "*.json");
            _layers = new LayerTable(maps["BeltAndCinder"]);
            _pockets = new PocketTable(maps["BeltShape"]);
        }

        [Test]
        public void Streaks_OfTheMap_AreSixPerHundredSquareUnits()
        {
            var numbers = _layers.Streaks;

            Assert.That(100f / (numbers.CellSize * numbers.CellSize), Is.EqualTo(6f).Within(Tolerance));
            Assert.That(numbers.CalmWidth, Is.GreaterThan(0f));
            Assert.That(numbers.PushSpeed, Is.GreaterThan(numbers.MaxSpeed));
        }

        [Test]
        public void IsShown_ByDistance_FillsUpTowardsTheCurrent()
        {
            var numbers = _layers.Streaks;
            Assert.That(CountShown(-1f, 0f, 0), Is.EqualTo(0));
            Assert.That(CountShown(numbers.CalmWidth * 0.99f, 0f, 0), Is.GreaterThan(CountShown(0.1f, 0f, 0)));
            Assert.That(CountShown(numbers.CalmWidth + 1f, 0f, 0), Is.EqualTo(400));
            Assert.That(CountShown(numbers.CalmWidth + numbers.To + 0.1f, 0f, 0), Is.EqualTo(0));
        }

        [Test]
        public void IsShown_SecondStreak_OnlyInAStrongCurrent()
        {
            var beyond = _layers.Streaks.CalmWidth + 1f;

            Assert.That(CountShown(beyond, 0.5f, 1), Is.InRange(120, 280));
            Assert.That(CountShown(1f, 1f, 1), Is.EqualTo(0));
        }

        [Test]
        public void At_WholeWay_FadesAtBothEnds()
        {
            var streak = RimStreak.Of(3, 7, 0, _layers.Streaks);
            var reach = _layers.Streaks.CellSize;
            for (var run = 0f; run < 40f; run += 0.1f)
            {
                var strength = streak.At(run, out var along);
                Assert.That(along, Is.InRange(-reach, reach));
                Assert.That(strength, Is.InRange(0f, 1f));
                if (Mathf.Abs(along) > reach * 0.98f)
                {
                    Assert.That(strength, Is.LessThan(0.2f));
                }
            }
        }

        [Test]
        public void IdlePuff_OverAMinute_ShowsOncePerPeriod()
        {
            var shown = 0;
            const float Step = 0.01f;
            for (var i = 0; i < 6000; i++)
            {
                if (IdlePuff.TryOf(i * Step, 1, _settings.PuffPeriod, _settings.PuffSeconds, out var puff))
                {
                    shown++;
                    Assert.That(puff.Alpha(IdlePuff.Dots - 1), Is.InRange(0f, 1f));
                }
            }

            Assert.That(shown * Step, Is.EqualTo(20f * _settings.PuffSeconds).Within(0.3f));
        }

        [TestCase(0.2f, true)]
        [TestCase(0.6f, false)]
        [TestCase(0.9f, true)]
        [TestCase(1.5f, false)]
        [TestCase(2.5f, true)]
        public void IsWreckOn_FlashesTwiceAndPauses(float time, bool expected)
        {
            Assert.That(BlinkMath.IsWreckOn(time), Is.EqualTo(expected));
        }

        [TestCase(0.5f, true)]
        [TestCase(1.5f, false)]
        [TestCase(2.5f, true)]
        public void IsMarkOn_EverySecondSecond(float time, bool expected)
        {
            Assert.That(BlinkMath.IsMarkOn(time), Is.EqualTo(expected));
        }

        [Test]
        public void Pockets_RealMap_HaveLampsInsideTheirMouths()
        {
            Assert.That(_pockets.TryGetMouth("NG-4:2", out _), Is.True);
            Assert.That(_pockets.TryGetMouth("NG-3", out var mouth), Is.True);
            Assert.That(PocketTable.LampColor(mouth, _settings), Is.EqualTo(_settings.MouthOxygen));
            Assert.That((mouth.Lamp(1, 0.6f) - mouth.Center).magnitude, Is.EqualTo(mouth.Width / 2f - 0.6f).Within(Tolerance));
            Assert.That(Vector2.Dot(mouth.Lamp(1, 0.6f) - mouth.Center, mouth.Direction), Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Hollow_MiddleOfTheKeel_IsInside()
        {
            Assert.That(_pockets.Hollow.Contains(_pockets.KeelFloor.Center), Is.True);
            Assert.That(_pockets.RoofHeight, Is.EqualTo(3f));
        }

        [Test]
        public void Shadow_Deeper_IsSmallerAndWeaker()
        {
            var shadow = _layers.Shadow;

            Assert.That(shadow.SizeAt(4f), Is.LessThan(shadow.SizeAt(1.5f)));
            Assert.That(shadow.AlphaAt(4f), Is.LessThan(shadow.AlphaAt(1.5f)));
            Assert.That(shadow.Reaches(5.1f), Is.False);
            Assert.That(shadow.SpotUnder(Vector2.zero, 2f), Is.EqualTo(new Vector2(0.32f, -0.32f)));
        }

        [Test]
        public void School_AnyMoment_KeepsItsBodiesTogether()
        {
            for (var cell = 0; cell < 50; cell++)
            {
                var school = SwimmerSchool.Of(0, cell, -cell, cell * 3.3f, _settings.SchoolCell, _settings.SchoolSpeed);
                Assert.That(school.Count, Is.InRange(4, SwimmerSchool.MaxCount));
                Assert.That(school.Clarity, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(school.Travelled), Is.LessThanOrEqualTo(_settings.SchoolCell * 0.35f + Tolerance));
                Assert.That(Mathf.Abs(school.Body(school.Count - 1).x), Is.LessThanOrEqualTo(1.8f));
            }
        }

        [Test]
        public void FingerShadows_LongerLayer_ReachesFurther()
        {
            var inner = new List<Vector2>();
            var outer = new List<Vector2>();

            FingerShadows.Shape(inner, Vector2.zero, 0, 1, 0f);
            FingerShadows.Shape(outer, Vector2.zero, 0, FingerShadows.Layers, 0f);

            Assert.That(outer[2].magnitude, Is.EqualTo(7.6f).Within(Tolerance));
            Assert.That(inner[2].magnitude, Is.LessThan(outer[2].magnitude));
        }

        [Test]
        public void Hides_WallTowardsTheCamera_OnlyWhenTallEnough()
        {
            var wall = MapSolid.Box("a", "Wreck", Vector2.zero, new Vector2(4f, 1f), 45f, 2f);
            var behind = IsoView.PlaneAway * 1.2f;

            // The box is turned until its long side faces the camera across the screen.
            var facing = MapSolid.Box("b", "Wreck", Vector2.zero, new Vector2(4f, 1f), -45f, 2f);
            Assert.That(CoverMath.Hides(facing, behind, 0.5f), Is.True);
            Assert.That(CoverMath.Hides(facing, behind, 1.5f), Is.False);
            Assert.That(CoverMath.Hides(facing, -behind, 0.5f), Is.False);
            Assert.That(CoverMath.Hides(wall, IsoView.PlaneRight * 1.2f + behind, 0.5f), Is.False);
        }

        [Test]
        public void Hides_Round_MatchesItsWidth()
        {
            var rock = MapSolid.Circle("a", "Asteroid", Vector2.zero, 1f, 2f);
            var behind = IsoView.PlaneAway * 1.5f;

            Assert.That(CoverMath.Hides(rock, behind, 0.5f), Is.True);
            Assert.That(CoverMath.Hides(rock, behind + IsoView.PlaneRight * 1.1f, 0.5f), Is.False);
        }

        [Test]
        public void BodyOutline_IsAsWideAsTheBodyAndAsTall()
        {
            var points = new Vector3[CoverMath.OutlinePoints];

            var count = CoverMath.BodyOutline(points, Vector2.zero, 0.35f, 1f);

            var bounds = new Bounds(OnScreen(points[0]), Vector3.zero);
            for (var i = 1; i < count; i++)
            {
                bounds.Encapsulate(OnScreen(points[i]));
            }

            Assert.That(bounds.size.x, Is.EqualTo(0.7f).Within(0.01f));
            Assert.That(bounds.size.y, Is.EqualTo((1f + 0.7f) * IsoView.Squash).Within(0.02f));
        }

        [Test]
        public void DashedLine_RoundACorner_KeepsItsRhythm()
        {
            var batch = new ShapeBatch();
            var points = new[] { Vector3.zero, new Vector3(1.5f, 0f, 0f), new Vector3(1.5f, 0f, 1.5f) };

            DashedLine.Add(batch, points, points.Length, false, new Vector2(0.5f, 0.5f), 0.02f, Color.white);

            // Three dashes of 3 u; the corner lies in a gap.
            Assert.That(batch.Vertices.Count, Is.EqualTo(3 * 4));
        }

        private int CountShown(float distance, float force, int index)
        {
            var numbers = _layers.Streaks;
            var shown = 0;
            for (var i = 0; i < 400; i++)
            {
                if (RimStreak.Of(i, i * 3, index, numbers).IsShown(index, distance, force, numbers, _settings.StreakCalmShare))
                {
                    shown++;
                }
            }

            return shown;
        }

        private static Vector3 OnScreen(Vector3 world)
        {
            return IsoView.ToScreen(new Vector2(world.x, world.z), world.y);
        }
    }
}
