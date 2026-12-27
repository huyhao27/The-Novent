using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class FlickerLimitTests
    {
        private const float Step = 0.02f;

        private readonly List<LightSourceDef> _flashes = new();
        private ContentDatabase _content;
        private LightSourceDef _far;

        [OneTimeSetUp]
        public void SetUp()
        {
            _content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            foreach (var place in new SceneLightTable(_content).All)
            {
                foreach (var lamp in place.Sources)
                {
                    if (lamp.Flicker.Kind == LightFlickerKind.Flash)
                    {
                        _flashes.Add(lamp);
                    }
                    else if (lamp.Flicker.Kind == LightFlickerKind.FarFlash)
                    {
                        _far = lamp;
                    }
                }
            }
        }

        [Test]
        public void At_FlashLamp_IsDarkMostOfTheTimeAndReachesFull()
        {
            var lamp = _flashes[0];
            var lit = 0;
            var brightest = 0f;
            var steps = 3000;
            for (var i = 0; i < steps; i++)
            {
                var state = FlickerMath.At(lamp.Flicker, lamp.Seed, false, lamp.Radius, 0f, i * Step);
                lit += state.Level > 0f ? 1 : 0;
                brightest = Mathf.Max(brightest, state.Level);
                Assert.That(state.IdleLevel, Is.EqualTo(0f));
            }

            Assert.That(brightest, Is.EqualTo(1f));
            Assert.That(lit, Is.InRange(1, steps / 3));
        }

        [Test]
        public void At_FarFlashAtNight_ComesMoreOftenThanByDay()
        {
            Assert.That(Bursts(_far, 1f), Is.GreaterThan(Bursts(_far, 0f) * 3 / 2));
        }

        [Test]
        public void Steady_Flash_StaysDark()
        {
            Assert.That(FlickerMath.Steady(_flashes[0].Flicker), Is.EqualTo(0f));
            Assert.That(FlickerMath.Steady(_far.Flicker), Is.EqualTo(0f));
        }

        [Test]
        public void Allows_FourthChangeWithinASecond_IsRefusedUntilOnePassed()
        {
            var limit = new FlickerLimit();
            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 1, 0, 0f), Is.True);
            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 2, 0, 0.2f), Is.True);
            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 3, 0, 0.4f), Is.True);

            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 4, 0, 0.6f), Is.False);
            // The same change keeps its answer, even when there is room again.
            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 4, 0, 1.1f), Is.False);
            Assert.That(limit.Allows(_flashes[0], LampChange.Damage, 5, 0, 1.1f), Is.True);
        }

        [Test]
        public void Allows_ChangesAtTheSameMoment_CountAsOne()
        {
            var limit = new FlickerLimit();
            for (var i = 0; i < 5; i++)
            {
                Assert.That(limit.Allows(_flashes[0], LampChange.Damage, i, 0, i * 0.001f), Is.True);
            }
        }

        [Test]
        public void Allows_BurstOfAnotherLampTooSoon_IsRefusedAsAWhole()
        {
            var limit = new FlickerLimit();
            var spacing = _flashes[0].Flicker.MinSpacing;

            Assert.That(limit.Allows(_flashes[0], LampChange.Flicker, 1, 0, 0f), Is.True);
            Assert.That(limit.Allows(_flashes[1], LampChange.Flicker, 1, 0, spacing * 0.5f), Is.False);
            Assert.That(limit.Allows(_flashes[1], LampChange.Flicker, 1, 1, spacing * 1.5f), Is.False);
            Assert.That(limit.Allows(_flashes[1], LampChange.Flicker, 2, 0, spacing * 2f), Is.True);
        }

        [Test]
        public void Run_RoomFullOfBrokenLamps_NeverChangesMoreThanThreeTimesASecond()
        {
            var flicker = new LampFlicker();
            var last = new Dictionary<LightSourceDef, float>();
            var changes = new List<float>();
            for (var time = 0f; time < 120f; time += Step)
            {
                flicker.Begin();
                for (var i = 0; i < 10; i++)
                {
                    flicker.Add(_flashes[i], new Vector2(i, 0f), Vector2.zero);
                }

                flicker.Run(time, 0f, false);
                for (var i = 0; i < 10; i++)
                {
                    var level = flicker.LevelOf(_flashes[i]);
                    if (last.TryGetValue(_flashes[i], out var before) && level > before + 0.01f &&
                        (changes.Count == 0 || time - changes[changes.Count - 1] >= 0.05f))
                    {
                        changes.Add(time);
                    }

                    last[_flashes[i]] = level;
                }
            }

            Assert.That(changes.Count, Is.GreaterThan(10));
            for (var i = FlickerLimit.MostPerSecond; i < changes.Count; i++)
            {
                Assert.That(changes[i] - changes[i - FlickerLimit.MostPerSecond], Is.GreaterThan(1f - Step * 1.5f));
            }
        }

        [Test]
        public void Run_MoreLampsThanTheKindAllows_FarthestStaySteady()
        {
            var flicker = new LampFlicker();
            var most = _flashes[0].Flicker.MaxOnScreen;
            for (var time = 0f; time < 60f; time += Step)
            {
                flicker.Begin();
                for (var i = 0; i <= most; i++)
                {
                    flicker.Add(_flashes[i], new Vector2(i, 0f), Vector2.zero);
                }

                flicker.Run(time, 0f, false);
                Assert.That(flicker.LevelOf(_flashes[most]), Is.EqualTo(0f));
            }
        }

        private static int Bursts(LightSourceDef lamp, float night)
        {
            var seen = new HashSet<int>();
            for (var time = 0f; time < 2000f; time += 0.05f)
            {
                var state = FlickerMath.At(lamp.Flicker, lamp.Seed, false, lamp.Radius, night, time);
                if (state.IsChange)
                {
                    seen.Add(state.Beat);
                }
            }

            return seen.Count;
        }
    }
}
