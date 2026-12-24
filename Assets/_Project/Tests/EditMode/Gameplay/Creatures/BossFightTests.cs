using System.Collections.Generic;
using System.Linq;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class BossFightTests
    {
        private const string North = "BS-1:NEO-N";

        private readonly List<CreatureHitEvent> _hits = new();
        private readonly List<BossDefeatedEvent> _defeats = new();
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(isExact: true);
            _hits.Clear();
            _defeats.Clear();
            EventBus<CreatureHitEvent>.Subscribe(_hits.Add);
            EventBus<BossDefeatedEvent>.Subscribe(_defeats.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Boss_NobodyInTheRoom_Waits()
        {
            Start(38f, 6f);

            _world.Run(5f);

            Assert.That(_world.System.Boss.IsFighting, Is.False);
            Assert.That(_world.System.Active.Select(c => c.Id), Is.EquivalentTo(new[] { "BS-1", North, "BS-1:NEO-S", "BS-1:NEO-E" }));
        }

        [Test]
        public void Anchor_HitByTheTether_LosesHpAndStartsTheFight()
        {
            Start(38f, 6f);

            _world.Hit(North, 5f);

            Assert.That(_world.System.Boss.IsFighting, Is.True);
            Assert.That(_hits[0].Amount, Is.EqualTo(5f));
        }

        [Test]
        public void Anchor_HitByAnotherTool_HasNoEffect()
        {
            Start(42f, 6f);

            _world.Hit(North, 5f, "TOL-000");

            Assert.That(_hits[0].Amount, Is.Zero);
            Assert.That(Target(North).Hp, Is.EqualTo(Target(North).MaxHp));
        }

        [Test]
        public void Body_Closed_IsNoTargetAndTakesNoDamage()
        {
            Start(42f, 6f);
            _world.Step();

            _world.Hit("BS-1", 50f);

            Assert.That(Target("BS-1").IsTargetable, Is.False);
            Assert.That(Target("BS-1").Hp, Is.EqualTo(Target("BS-1").MaxHp));
        }

        [Test]
        public void Boss_LastAnchorBreaks_CannotBeHurtUntilLoose()
        {
            Start(42f, 6f);
            _world.Step();

            BreakAnchors();

            Assert.That(_world.System.Boss.Phase, Is.EqualTo(2));
            Assert.That(_world.System.Active.Select(c => c.Id), Is.EqualTo(new[] { "BS-1" }));
            _world.Run(1.9f);
            Assert.That(Target("BS-1").Mood, Is.EqualTo(CreatureMood.Calm));
            Assert.That(_world.System.Boss.IsCoreOpen, Is.False);
            _world.Run(0.2f);
            Assert.That(Target("BS-1").Mood, Is.EqualTo(CreatureMood.Chasing));
        }

        [Test]
        public void Boss_InPhaseOne_CallsHelpUpToTheCap()
        {
            var player = Start(41f, 6f);
            player.IsInvulnerable = true;

            _world.Run(21f);
            Assert.That(Summoned(), Has.Count.EqualTo(2));
            _world.Run(20f);
            Assert.That(Summoned(), Has.Count.EqualTo(3));
            _world.Run(20f);
            Assert.That(Summoned(), Has.Count.EqualTo(3));

            foreach (var krill in Summoned())
            {
                Assert.That(krill.Position.x, Is.InRange(40f, 56f));
                Assert.That(krill.Position.y, Is.InRange(0f, 12f));
            }
        }

        [Test]
        public void Boss_EveryoneLeavesTheRoom_StartsOver()
        {
            var player = Start(41f, 6f);
            player.IsInvulnerable = true;
            _world.Run(21f);
            _world.Hit(North, 5f);

            player.Position = new Vector2(30f, 6f);
            _world.Run(9.8f);
            Assert.That(_world.System.Boss.IsFighting, Is.True);
            _world.Run(0.4f);

            Assert.That(_world.System.Boss.IsFighting, Is.False);
            Assert.That(Target(North).Hp, Is.EqualTo(Target(North).MaxHp));
            Assert.That(Summoned(), Is.Empty);
        }

        [Test]
        public void Boss_CrewGoesBackToTheBelt_StartsOverMeanwhile()
        {
            Start(41f, 6f);
            BreakAnchors();
            _world.System.EnterScene(CreatureTestWorld.Belt());
            Assert.That(_world.System.Boss, Is.Null);

            _world.Run(11f);
            _world.System.EnterScene(CreatureTestWorld.Cinder());

            Assert.That(_world.System.Boss.AnchorsLeft, Is.EqualTo(3));
        }

        [Test]
        public void Boss_Beaten_IsAnnouncedOnceAndGone()
        {
            // Every lunge misses, which is what opens the core.
            Start(41f, 6f).IsInvulnerable = true;

            Defeat();
            _world.Run(1f);

            Assert.That(_defeats, Has.Count.EqualTo(1));
            Assert.That(_world.System.Boss, Is.Null);
            Assert.That(_world.System.Active, Is.Empty);
        }

        [Test]
        public void Boss_BeatenOnAnEarlierTrip_DoesNotReturn()
        {
            _world.Story.Flags.Add(StoryFlags.BossDefeated);

            Start(41f, 6f);

            Assert.That(_world.System.Boss, Is.Null);
            Assert.That(_world.System.Active, Is.Empty);
        }

        [Test]
        public void Boss_TwoPlayers_IsTougher()
        {
            Start(41f, 6f);
            _world.Step();
            var solo = Target("BS-1").MaxHp;

            _world.AddPlayer(41f, 8f);
            _world.StartTrip(CreatureTestWorld.Cinder());
            _world.Step();

            Assert.That(Target("BS-1").MaxHp, Is.EqualTo(solo * 1.6f).Within(0.01f));
        }

        private FakeFlyer Start(float x, float z)
        {
            var player = _world.AddPlayer(x, z);
            _world.StartTrip(CreatureTestWorld.Cinder());
            return player;
        }

        private ICreature Target(string id)
        {
            Assert.That(_world.System.TryGet(id, out var target), Is.True, id);
            return target;
        }

        private List<ICreature> Summoned()
        {
            return _world.System.Active.Where(c => c.SpeciesId == "DL-G04").ToList();
        }

        private void BreakAnchors()
        {
            foreach (var target in _world.System.Active)
            {
                if (target.Id != GameIds.Boss)
                {
                    _world.Hit(target.Id, 999f);
                }
            }
        }

        private void Defeat()
        {
            BreakAnchors();
            for (var i = 0; i < 10000 && _world.System.Boss != null; i++)
            {
                _world.Step();
                if (_world.System.Boss.IsCoreOpen)
                {
                    _world.Hit(GameIds.Boss, 999f);
                }
            }
        }
    }
}
