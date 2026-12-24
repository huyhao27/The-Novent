using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class LocalFlyerOxygenTests
    {
        private const float Close = 0.001f;

        private PlayerRig _rig;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void Step_LongTrip_DrainsExactlyOnePerSecond()
        {
            var flyer = _rig.Launch();

            _rig.Run(15000);

            Assert.That(flyer.Oxygen, Is.EqualTo(30f).Within(Close));
            Assert.That(flyer.OxygenDrain, Is.EqualTo(1f));
        }

        [Test]
        public void Step_FallingPastEachThreshold_WarnsOncePerLevel()
        {
            _rig.Stats.MaxOxygen = 10f;
            _rig.Launch();
            var levels = new List<int>();
            EventBus<OxygenWarningEvent>.Subscribe(e => levels.Add(e.Level));

            _rig.Run(249);
            Assert.That(levels, Is.Empty);
            _rig.Run(1);
            Assert.That(levels, Is.EqualTo(new[] { 1 }));
            _rig.Run(200);

            Assert.That(levels, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void Step_RefilledAboveAThreshold_WarnsAgain()
        {
            _rig.Stats.MaxOxygen = 10f;
            var flyer = _rig.Launch();
            var levels = new List<int>();
            EventBus<OxygenWarningEvent>.Subscribe(e => levels.Add(e.Level));
            _rig.Run(260);

            flyer.RestoreFromCache(5f);
            _rig.Run(260);

            Assert.That(levels, Is.EqualTo(new[] { 1, 1 }));
        }

        [Test]
        public void Step_OutOfOxygen_AnnouncesOnceAndFreezes()
        {
            _rig.Stats.MaxOxygen = 1f;
            var flyer = _rig.Launch();
            var deaths = 0;
            EventBus<OxygenDepletedEvent>.Subscribe(_ => deaths++);

            _rig.Run(200, new Novent.Gameplay.Shared.Input.PlayerCommand { Move = Vector2.right });

            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(flyer.CanInteract, Is.False);
            Assert.That(flyer.Velocity, Is.EqualTo(Vector2.zero));
            Assert.That(flyer.TakeHit(new FlyerHit { OxygenDamage = 1f }), Is.False);
            Assert.That(flyer.RestoreOxygen(40f), Is.Zero);
        }

        [Test]
        public void Restore_InTheStepOxygenRanOut_SavesThePlayer()
        {
            _rig.Stats.MaxOxygen = 1f;
            var flyer = _rig.Launch();
            var deaths = 0;
            EventBus<OxygenDepletedEvent>.Subscribe(_ => deaths++);
            _rig.Run(50);
            Assert.That(flyer.Oxygen, Is.Zero);
            Assert.That(flyer.CanInteract, Is.True, "a hold that finishes in this step still counts");

            flyer.RestoreFromCache(1f);
            _rig.Run(10);

            Assert.That(deaths, Is.Zero);
        }

        [Test]
        public void RestoreOxygen_SeveralBottles_StopAtAQuarterOfTheTank()
        {
            var flyer = _rig.Launch();
            _rig.Run(10000);
            Assert.That(flyer.BottleRestoreLeft, Is.EqualTo(82.5f).Within(Close));

            Assert.That(flyer.RestoreOxygen(40f), Is.EqualTo(40f).Within(Close));
            Assert.That(flyer.RestoreOxygen(40f), Is.EqualTo(40f).Within(Close));
            Assert.That(flyer.RestoreOxygen(40f), Is.EqualTo(2.5f).Within(Close));
            Assert.That(flyer.RestoreOxygen(40f), Is.Zero);
            Assert.That(flyer.BottleRestoreLeft, Is.Zero);
        }

        [Test]
        public void RestoreOxygen_NearlyFullTank_AddsOnlyWhatFitsAndCountsOnlyThat()
        {
            var flyer = _rig.Launch();
            _rig.Run(500);

            Assert.That(flyer.RestoreOxygen(40f), Is.EqualTo(10f).Within(Close));

            Assert.That(flyer.Oxygen, Is.EqualTo(330f).Within(Close));
            Assert.That(flyer.BottleRestoreLeft, Is.EqualTo(72.5f).Within(Close));
        }

        [Test]
        public void ToggleInfiniteOxygen_On_StopsEveryLoss()
        {
            var flyer = _rig.Launch();
            flyer.ToggleInfiniteOxygen();

            flyer.TakeHit(new FlyerHit { IsHazard = true, OxygenDamage = 50f });
            _rig.Run(100);

            Assert.That(flyer.Oxygen, Is.EqualTo(330f));
        }
    }
}
