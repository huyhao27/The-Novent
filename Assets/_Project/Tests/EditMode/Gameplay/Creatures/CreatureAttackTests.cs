using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class CreatureAttackTests
    {
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(isExact: true);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Attack_FlyerDodgesTheWholeRush_TakesNoHit()
        {
            var player = StartEel(24f);
            player.IsInvulnerable = true;

            RunUntil(CreatureMood.Recovering);

            Assert.That(player.Hits, Is.Empty);
        }

        [Test]
        public void Attack_DodgeEndsInsideTheRush_HitsAfterAll()
        {
            var player = StartEel(24f);
            player.IsInvulnerable = true;
            RunUntil(CreatureMood.Attacking);

            player.IsInvulnerable = false;
            player.Position = _world.Animal(0).Position;
            RunUntil(CreatureMood.Recovering);

            Assert.That(player.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        public void Attack_TouchesForManySteps_HitsOnce()
        {
            var player = StartEel(24f);
            RunUntil(CreatureMood.Attacking);

            while (_world.Animal(0).Mood == CreatureMood.Attacking)
            {
                player.Position = _world.Animal(0).Position;
                _world.Step();
            }

            Assert.That(player.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        public void Attack_HitsAnotherMachinesFlyer_OnlyThatMachineReports()
        {
            _world.AddPlayer(5f, 35f);
            var remote = _world.AddPlayer(24f, 20f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 20f, 20f, 1)));
            _world.Place(0, 20f, 20f, 0f);

            RunUntil(CreatureMood.Recovering);

            Assert.That(remote.Hits, Is.Empty);
        }

        [Test]
        public void SuffocatingFlyerWithSomeOxygen_IsNotATarget()
        {
            var player = StartEel(24f);
            player.SuffocationSeconds = 10f;
            _world.Run(2f);

            Assert.That(player.Hits, Is.Empty);
            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Calm));
        }

        [Test]
        public void Attack_DuringTheWarning_IsShown()
        {
            StartEel(24f);
            RunUntil(CreatureMood.Telegraphing);

            Assert.That(_world.Animal(0).Attack, Is.Not.Null);

            RunUntil(CreatureMood.Recovering);
            Assert.That(_world.Animal(0).Attack, Is.Null);
        }

        [Test]
        public void Eel_PlayerBehindAWall_StaysCalm()
        {
            _world.AddPlayer(24f, 20f);
            var wall = MapSolid.Box("W", "Wall", new Vector2(22f, 20f), new Vector2(0.5f, 12f), 0f, 1f);
            _world.StartTrip(CreatureTestWorld.Belt(new[] { wall }, CreatureTestWorld.Site("DL-G05", 20f, 20f, 1)));
            _world.Place(0, 20f, 20f, 0f);

            _world.Run(2f);

            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Calm));
        }

        [Test]
        public void Eel_PlayerOutOfOxygen_IsNoTarget()
        {
            var player = StartEel(24f);
            player.Oxygen = 0f;

            _world.Run(2f);

            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Calm));
        }

        private FakeFlyer StartEel(float playerX)
        {
            var player = _world.AddPlayer(playerX, 20f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 20f, 20f, 1)));
            _world.Place(0, 20f, 20f, 0f);
            return player;
        }

        private void RunUntil(CreatureMood mood)
        {
            for (var i = 0; i < 500 && _world.Animal(0).Mood != mood; i++)
            {
                _world.Step();
            }
            Assert.That(_world.Animal(0).Mood, Is.EqualTo(mood));
        }
    }
}
