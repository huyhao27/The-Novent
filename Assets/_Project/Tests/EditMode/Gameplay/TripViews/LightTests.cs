using System.Collections.Generic;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Reads the real tables, so a renamed column fails here.</summary>
    public sealed class LightTests
    {
        private const float Tolerance = 1e-3f;

        private ContentDatabase _content;
        private SceneLightTable _lights;

        [OneTimeSetUp]
        public void SetUp()
        {
            _content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            _lights = new SceneLightTable(_content);
        }

        [Test]
        public void Table_EveryLamp_BelongsToAScene()
        {
            var lamps = 0;
            foreach (var scene in _lights.All)
            {
                lamps += scene.Sources.Count;
            }

            Assert.That(lamps, Is.EqualTo(_content.Rows("LightSource").Count));
        }

        [TestCase("BEN-EMBER")]
        [TestCase("VG1")]
        [TestCase("VG8")]
        [TestCase("C1")]
        [TestCase("C7")]
        public void Table_PlacesOfATrip_AreLit(string id)
        {
            Assert.That(_lights.TryGet(id, out var scene), Is.True);
            Assert.That(scene.Ambient, Is.InRange(0.01f, 1f));
        }

        [Test]
        public void Level_EveryKind_StaysBetweenDarkAndFull()
        {
            foreach (var row in _content.Rows("LightFlicker"))
            {
                var flicker = new LightFlickerDef(row);
                for (var time = 0f; time < 30f; time += 0.02f)
                {
                    var level = FlickerMath.Level(flicker, 7, false, time, out _);
                    Assert.That(level, Is.InRange(0f, 1f), row.Id);
                }

                Assert.That(FlickerMath.Steady(flicker), Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Level_MainLampChattering_NeverGoesOut()
        {
            var flicker = Find(LightFlickerKind.Flicker);
            var lowest = 1f;
            var bursts = new HashSet<int>();
            for (var time = 0f; time < 120f; time += 0.02f)
            {
                lowest = Mathf.Min(lowest, FlickerMath.Level(flicker, 3, true, time, out var burst));
                bursts.Add(burst);
            }

            Assert.That(lowest, Is.InRange(0.3f, 0.6f));
            // Every period has one, and "no burst" is in the set too.
            Assert.That(bursts.Count, Is.GreaterThan(120f / flicker.PeriodMax));
        }

        [Test]
        public void At_LampInARoom_LightsItsRoomOnly()
        {
            var room = new Rect(0f, 0f, 10f, 10f);
            var map = new LightMap(new LightSettings()) { Base = new Color(0.4f, 0.4f, 0.4f) };
            map.Lights.Add(new PointLight { Position = new Vector2(5f, 1f), Radius = 6f, Color = Color.white, Strength = 0.5f, Room = room });

            Assert.That(map.At(new Vector2(5f, 1.5f)).r, Is.GreaterThan(0.5f));
            Assert.That(map.At(new Vector2(9f, 13f)).r, Is.EqualTo(0.4f).Within(Tolerance));
        }

        [Test]
        public void At_CornerOfARoom_IsDarkerThanTheMiddle()
        {
            var map = new LightMap(new LightSettings());
            map.Rooms.Add(new LitRoom { Floor = new Rect(0f, 0f, 20f, 20f), Ambient = Color.white * 0.5f, CornerDark = 0.3f, Weight = 1f });

            Assert.That(map.At(new Vector2(10f, 10f)).r, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(map.At(new Vector2(0.1f, 0.1f)).r, Is.LessThan(0.45f));
        }

        [TestCase(1f, 1f, 1f)]
        [TestCase(0.5f, 0.5f, 0.5f)]
        [TestCase(0.8f, 0.5f, 0.3f)]
        [TestCase(1.3f, 1.2f, 1f)]
        public void Of_LaidOverASurface_MultipliesIt(float red, float green, float blue)
        {
            const float Surface = 0.1f;

            var veil = LightVeil.Of(new Color(red, green, blue));

            Assert.That(Under(veil.r, Surface), Is.EqualTo(Surface * LightVeil.ToLinear(red)).Within(Tolerance));
            Assert.That(Under(veil.g, Surface), Is.EqualTo(Surface * LightVeil.ToLinear(green)).Within(Tolerance));
            Assert.That(Under(veil.b, Surface), Is.EqualTo(Surface * LightVeil.ToLinear(blue)).Within(Tolerance));
        }

        [Test]
        public void Step_NewPlace_FadesInWhileTheOldFadesOut()
        {
            _lights.TryGet("VG1", out var here);
            _lights.TryGet("VG2", out var there);
            var places = new PlaceBlend();
            places.Aim(here, 1f);
            places.Step(0.1f, 1f);

            places.Aim(there, 1f);
            places.Step(0.25f, 1f);

            Assert.That(places.Count, Is.EqualTo(2));
            places.Get(0, out var old);
            places.Get(1, out var fresh);
            Assert.That(old, Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(fresh, Is.EqualTo(0.25f).Within(Tolerance));
            for (var i = 0; i < 4; i++)
            {
                places.Aim(there, 1f);
                places.Step(0.25f, 1f);
            }

            Assert.That(places.Count, Is.EqualTo(1));
        }

        [Test]
        public void At_ManyLampsOnOneSpot_StayUnderTheGainAndKeepTheirColour()
        {
            var settings = new LightSettings();
            var map = new LightMap(settings) { Base = Color.white * 0.5f };
            for (var i = 0; i < 4; i++)
            {
                map.Lights.Add(new PointLight { Radius = 4f, Strength = 1f, Color = new Color(1f, 0.5f, 0.25f) });
            }

            var light = map.At(Vector2.zero);

            Assert.That(light.r, Is.LessThanOrEqualTo(settings.MaxGain));
            Assert.That(light.g / light.r, Is.LessThan(0.7f));
        }

        // What the blend of the light sheet does: twice the sheet times the picture.
        private static float Under(float gamma, float surface)
        {
            return 2f * LightVeil.ToLinear(gamma) * surface;
        }

        private LightFlickerDef Find(LightFlickerKind kind)
        {
            foreach (var row in _content.Rows("LightFlicker"))
            {
                var flicker = new LightFlickerDef(row);
                if (flicker.Kind == kind)
                {
                    return flicker;
                }
            }

            throw new AssertionException($"LightFlicker has no {kind}.");
        }
    }
}
