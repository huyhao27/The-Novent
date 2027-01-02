using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class CreatureRequestTests
    {
        private static readonly PlayerId s_second = new(1);

        private readonly List<CreatureHitEvent> _hits = new();
        private readonly List<CreatureDiedEvent> _deaths = new();
        private readonly List<CreatureCapturedEvent> _captures = new();
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(isExact: true);
            _hits.Clear();
            _deaths.Clear();
            _captures.Clear();
            EventBus<CreatureHitEvent>.Subscribe(_hits.Add);
            EventBus<CreatureDiedEvent>.Subscribe(_deaths.Add);
            EventBus<CreatureCapturedEvent>.Subscribe(_captures.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Damage_PartOfHp_ReportsHpLost()
        {
            Start("DL-G05", 1);

            _world.Hit("S:0", 12f);

            Assert.That(_world.Animal(0).Hp, Is.EqualTo(_world.Animal(0).MaxHp - 12f));
            Assert.That(_hits, Has.Count.EqualTo(1));
            Assert.That(_hits[0].Amount, Is.EqualTo(12f));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        public void Damage_NotAPositiveAmount_IsIgnored(float amount)
        {
            Start("DL-G05", 1);

            _world.Hit("S:0", amount);

            Assert.That(_world.Animal(0).Hp, Is.EqualTo(_world.Animal(0).MaxHp));
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void Damage_AllHp_LeavesADeadSpecimen()
        {
            Start("DL-G01", 1);
            var weight = _world.Animal(0).WeightGrams;

            _world.Hit("S:0", 999f);

            Assert.That(_world.System.Active, Is.Empty);
            Assert.That(_deaths, Has.Count.EqualTo(1));
            Assert.That(_deaths[0].Remains.IsLive, Is.False);
            Assert.That(_deaths[0].Remains.SpeciesId, Is.EqualTo("DL-G01"));
            Assert.That(_deaths[0].Remains.WeightGrams, Is.EqualTo(weight));
        }

        [Test]
        public void Damage_KillsOneOfAGroup_TheOthersReact()
        {
            Start("DL-G04", 3);

            _world.Hit("S:0", 999f);

            Assert.That(_world.System.Active, Has.Count.EqualTo(2));
            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Alert));
            Assert.That(_world.Animal(1).Mood, Is.EqualTo(CreatureMood.Alert));
        }

        [Test]
        public void Damage_WhileSomeoneReadsTheList_DoesNotChangeTheirList()
        {
            Start("DL-G01", 3);

            foreach (var creature in _world.System.Active)
            {
                _world.Hit(creature.Id, 999f);
            }

            Assert.That(_deaths, Has.Count.EqualTo(3));
        }

        [Test]
        public void Specimens_OfTwoTrips_HaveDifferentIds()
        {
            Start("DL-G01", 1);
            _world.Hit("S:0", 999f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 20f, 20f, 1)), tripIndex: 2);
            _world.Hit("S:0", 999f);

            Assert.That(_deaths[0].Remains.Id, Is.Not.EqualTo(_deaths[1].Remains.Id));
        }

        [Test]
        public void Stun_GunSeconds_AreScaledBySpecies()
        {
            Start("DL-G05", 1);

            _world.Channel.Send(new StunCreatureRequest { CreatureId = "S:0", Seconds = 4f });

            var eel = _world.Animal(0);
            Assert.That(eel.Mood, Is.EqualTo(CreatureMood.Stasis));
            Assert.That(eel.StasisRemaining, Is.EqualTo(4f * eel.Species.Definition.Stasis.DurationMultiplier).Within(1e-4f));
        }

        [Test]
        public void Stun_WearsOff_FightsBack()
        {
            Start("DL-G05", 1);
            _world.Channel.Send(new StunCreatureRequest { CreatureId = "S:0", Seconds = 1f });
            var stasis = _world.Animal(0).Species.Definition.Stasis;

            _world.Run(stasis.DurationMultiplier + stasis.WakeSeconds + 0.1f);

            Assert.That(_world.Animal(0).Mood, Is.Not.EqualTo(CreatureMood.Stasis).And.Not.EqualTo(CreatureMood.Calm));
        }

        [TestCase("DL-G01", CreatureMood.Calm, CreatureMood.Fleeing)]
        [TestCase("DL-G04", CreatureMood.Alert, CreatureMood.Alert)]
        public void Hold_OneOfTheGroup_OnlySwarmReactsBeforeRelease(string species, CreatureMood held, CreatureMood released)
        {
            Start(species, 2);

            _world.Hold("S:0", true);
            Assert.That(_world.Animal(0).Holder, Is.EqualTo(PlayerId.Local));
            Assert.That(_world.Animal(1).Mood, Is.EqualTo(held));

            _world.Hold("S:0", false);
            Assert.That(_world.Animal(1).Mood, Is.EqualTo(released));
        }

        [Test]
        public void Hold_ByTwoPlayers_FirstKeepsIt()
        {
            Start("DL-G01", 1);
            _world.AddPlayer(21f, 22f);
            _world.Hold("S:0", true);

            _world.Player = s_second;
            _world.Hold("S:0", true);
            _world.Hold("S:0", false);
            Capture("S:0");

            Assert.That(_world.Animal(0).Holder, Is.EqualTo(PlayerId.Local));
            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Struggling));
            Assert.That(_captures, Is.Empty);
        }

        [Test]
        public void Hold_LetGo_IsFreeForOthersAndReacts()
        {
            Start("DL-G01", 1);
            _world.Hold("S:0", true);

            _world.Hold("S:0", false);

            Assert.That(_world.Animal(0).Holder, Is.Null);
            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Fleeing));
        }

        [Test]
        public void Hold_WhileInStasis_StillShowsAsTaken()
        {
            Start("DL-G01", 1);
            _world.Channel.Send(new StunCreatureRequest { CreatureId = "S:0", Seconds = 3f });

            _world.Hold("S:0", true);

            Assert.That(_world.Animal(0).Mood, Is.EqualTo(CreatureMood.Struggling));
        }

        [Test]
        public void Hold_HolderLeavesTheGame_LetsItGo()
        {
            Start("DL-G01", 1);
            _world.Hold("S:0", true);
            _world.Flyers.List.Clear();

            _world.Step();

            Assert.That(_world.Animal(0).Holder, Is.Null);
        }

        [Test]
        public void Hold_FightingAnimal_MovesSlowerThanAFreeOne()
        {
            Start("DL-G02", 1);
            var ray = _world.Animal(0);
            _world.Hold("S:0", true);

            _world.Run(0.5f);

            var speed = ray.Body.Velocity.magnitude;
            Assert.That(speed, Is.GreaterThan(0f));
            Assert.That(speed, Is.LessThan(ray.Species.StruggleSpeed * 0.95f));
        }

        [TestCase(1f, 3)]
        [TestCase(0.7f, 3)]
        [TestCase(0.69f, 2)]
        [TestCase(0.3f, 2)]
        [TestCase(0.29f, 1)]
        public void Capture_HpLeft_DecidesStars(float hpShare, int stars)
        {
            Start("DL-G01", 1);
            var moth = _world.Animal(0);
            if (hpShare < 1f)
            {
                _world.Hit("S:0", moth.MaxHp * (1f - hpShare));
            }

            Capture("S:0");

            Assert.That(_captures, Has.Count.EqualTo(1));
            Assert.That(_captures[0].Specimen.Stars, Is.EqualTo(stars));
            Assert.That(_captures[0].Specimen.IsLive, Is.True);
            Assert.That(_world.System.Active, Is.Empty);
        }

        [Test]
        public void Capture_FromTooFar_IsRefused()
        {
            Start("DL-G01", 1);
            _world.Flyers.List[0].Position = new Vector2(55f, 35f);

            Capture("S:0");

            Assert.That(_captures, Is.Empty);
            Assert.That(_world.System.Active, Has.Count.EqualTo(1));
        }

        [Test]
        public void Requests_ForUnknownCreatures_AreIgnored()
        {
            Start("DL-G01", 1);

            _world.Hit("nobody", 5f);
            _world.Hold("nobody", true);
            Capture("nobody");
            _world.Channel.Send(new StunCreatureRequest { CreatureId = "nobody", Seconds = 1f });

            Assert.That(_hits, Is.Empty);
            Assert.That(_captures, Is.Empty);
        }

        private void Start(string speciesId, int count)
        {
            _world.AddPlayer(22f, 20f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site(speciesId, 20f, 20f, count)));
        }

        private void Capture(string id)
        {
            _world.Channel.Send(new CaptureCreatureRequest { CreatureId = id });
        }
    }
}
