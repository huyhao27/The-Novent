using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Novent.Core.Session;
using Novent.Gameplay.Gear.Interaction;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Interaction;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    public class GearInteractionTests
    {
        private const string Board = "RES-104";
        private const string Ore = "RES-103";
        private const string LooseScrap = "SLV-101";
        private const string IronVein = "SLV-102";
        private const string Crate = "SLV-104";
        private const string ReinforcedCrate = "SLV-112";
        private const string SalvageCutter = "TOL-606";

        private readonly List<InteractionOption> _options = new();
        private GearRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new GearRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void Container_Plain_HoldThreeSecondsThenLootDrops()
        {
            _rig.AddNode(Crate, new Vector2(1f, 0f), new ItemAmount(Board, 1));
            var loot = new LootInteractions(_rig.Gear, _rig.Requests);

            var option = Collect(loot).Single();
            Assert.That(option.Kind, Is.EqualTo(InteractionKinds.Container));
            Assert.That(option.HoldSeconds, Is.EqualTo(3f));
            Assert.That(option.Availability.IsOk, Is.True);
            Assert.That(loot.CanContinue(_rig.Flyer, option), Is.True);

            _rig.Flyer.Position = new Vector2(-0.6f, 0f);
            Assert.That(loot.CanContinue(_rig.Flyer, option), Is.False);

            loot.Complete(_rig.Flyer, option);
            Assert.That(_rig.Gear.Drops.Single().Item.ItemId, Is.EqualTo(Board));
            Assert.That(loot.CanContinue(_rig.Flyer, option), Is.False);
        }

        [TestCase(1, "gear.need-tool-tier(tool.TOL-606, 2)")]
        [TestCase(2, null)]
        public void Container_Reinforced_NeedsCutterTierOnBelt(int level, string reason)
        {
            _rig.Dispose();
            _rig = new GearRig(equipment =>
            {
                equipment.Loadout[3] = SalvageCutter;
                equipment.Levels[SalvageCutter] = level;
            });
            _rig.AddNode(ReinforcedCrate, Vector2.zero);

            var option = Collect(new LootInteractions(_rig.Gear, _rig.Requests)).Single();

            Assert.That(option.Availability.IsOk, Is.EqualTo(reason == null));
            Assert.That(option.Availability.Reason.ToString(), Is.EqualTo(reason ?? string.Empty));
        }

        [Test]
        public void LooseAndDrop_NearerOneIsOffered()
        {
            var vein = _rig.AddNode(IronVein, new Vector2(0.5f, 0f), new ItemAmount(Board, 1));
            _rig.TakeNode(PlayerId.Local, vein.Id);
            var loose = _rig.AddNode(LooseScrap, new Vector2(1f, 0f), new ItemAmount(Board, 1));
            var loot = new LootInteractions(_rig.Gear, _rig.Requests);

            Assert.That(Collect(loot).Single().Kind, Is.EqualTo(InteractionKinds.Drop));
            loot.Complete(_rig.Flyer, _options[0]);
            Assert.That(_rig.Gear.Cargo.Items.Single().Quantity, Is.EqualTo(1));

            Assert.That(Collect(loot).Single().TargetId, Is.EqualTo(loose.Id));
            loot.Complete(_rig.Flyer, _options[0]);
            Assert.That(_rig.Gear.Cargo.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(Collect(loot), Is.Empty);
        }

        [Test]
        public void Loose_NothingFits_ShownWithReason()
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.CargoGrams = 1100);
            _rig.AddNode(LooseScrap, Vector2.zero, new ItemAmount(Ore, 2));

            var option = Collect(new LootInteractions(_rig.Gear, _rig.Requests)).Single();

            Assert.That(option.Availability.Reason.Key, Is.EqualTo("gear.cargo-full"));
        }

        [Test]
        public void HandCapture_OnlyWhileInStasisAndClose()
        {
            var ray = _rig.AddCreature("DL-G02", 20f, 20f, 1.4f);
            var hand = new HandCaptureInteraction(_rig.Gear, GearRig.Content, _rig.Requests);
            Assert.That(Collect(hand), Is.Empty);

            ray.Mood = CreatureMood.Stasis;
            ray.StasisRemaining = 2f;
            var option = Collect(hand).Single();
            Assert.That(option.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(hand.CanContinue(_rig.Flyer, option), Is.True);

            ray.StasisRemaining = 0f;
            Assert.That(hand.CanContinue(_rig.Flyer, option), Is.False);

            ray.StasisRemaining = 1f;
            ray.Position = new Vector2(1.6f, 0f);
            Assert.That(hand.CanContinue(_rig.Flyer, option), Is.False);

            hand.Complete(_rig.Flyer, option);
            Assert.That(_rig.Gear.Cargo.Specimens.Single().SpeciesId, Is.EqualTo("DL-G02"));
        }

        [Test]
        public void HandCapture_ArcEel_NeverOffered()
        {
            var eel = _rig.AddCreature("DL-G05", 20f, 80f, 1f);
            eel.Mood = CreatureMood.Stasis;
            eel.StasisRemaining = 2f;

            Assert.That(Collect(new HandCaptureInteraction(_rig.Gear, GearRig.Content, _rig.Requests)), Is.Empty);
        }

        [Test]
        public void Bottle_Used_RestoresOxygenAndLeavesCargo()
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Bottles = 2);
            var bottle = new BottleInteraction(_rig.Gear, GearRig.Content, _rig.Requests);

            var option = Collect(bottle).Single();
            Assert.That(option.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(option.Button, Is.EqualTo(InteractionButton.Bottle));
            Assert.That(option.Interrupts, Is.EqualTo(InteractionInterrupts.AnyHit | InteractionInterrupts.Dash));

            bottle.Complete(_rig.Flyer, option);
            Assert.That(_rig.Flyer.Oxygen, Is.EqualTo(140f));
            Assert.That(_rig.Gear.Cargo.Bottles, Is.EqualTo(1));
            Assert.That(_rig.Gear.Cargo.UsedGrams, Is.EqualTo(1000));
        }

        [Test]
        public void Bottle_FullTankDashingOrCapReached_NotUsable()
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Bottles = 1);
            var bottle = new BottleInteraction(_rig.Gear, GearRig.Content, _rig.Requests);

            _rig.Flyer.BottleRestoreLeft = 0f;
            Assert.That(Collect(bottle).Single().Availability.Reason.Key, Is.EqualTo("gear.bottle-limit"));

            _rig.Flyer.IsDashing = true;
            Assert.That(Collect(bottle), Is.Empty);

            _rig.Flyer.IsDashing = false;
            _rig.Flyer.Oxygen = _rig.Flyer.MaxOxygen;
            Assert.That(Collect(bottle), Is.Empty);
        }

        private List<InteractionOption> Collect(IInteractionProvider provider)
        {
            _options.Clear();
            provider.Collect(_rig.Flyer, _options);
            return _options;
        }
    }
}
