using System.Linq;
using NUnit.Framework;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    public class ToolbeltTests
    {
        private const string Moth = "DL-G01";
        private const string Eel = "DL-G05";
        private const string ThermalCutter = "TOL-605";
        private const string SalvageCutter = "TOL-606";
        private const string IronVein = "SLV-102";
        private const string IceChunk = "SLV-103";

        private GearRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new GearRig(equipment => equipment.Loadout =
                new[] { GameIds.PlasmaTether, GameIds.PlasmaRifle, null, GameIds.MiningDrill });
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void SelectSlot_NumberAndWheel_SkipEmptySlotsAndWrap()
        {
            _rig.SelectSlot(3);
            Assert.That(_rig.Gear.Belt.ActiveIndex, Is.EqualTo(0));

            _rig.Step(new PlayerCommand { SlotStep = -1 });
            Assert.That(_rig.Gear.Belt.ActiveIndex, Is.EqualTo(3));

            _rig.Step(new PlayerCommand { SlotStep = -1 });
            Assert.That(_rig.Gear.Belt.ActiveIndex, Is.EqualTo(1));

            _rig.Step(new PlayerCommand { SlotStep = 1 }, 2);
            Assert.That(_rig.Gear.Belt.ActiveIndex, Is.EqualTo(0));
        }

        [Test]
        public void Guide_StickAndWallBeforeCreature_StopsAtWallAndOmitsTarget()
        {
            _rig.AddCreature(Moth, 10f, 10f);
            var command = new PlayerCommand { IsAiming = true, StickAimOffset = Vector2.right * 8f };
            _rig.Step(command);
            Assert.That(_rig.Gear.Belt.Guide.Kind, Is.EqualTo(AimGuideKind.Hit));

            _rig.Geometry.WallX = 3f;
            _rig.Step(command);
            var guide = _rig.Gear.Belt.Guide;
            Assert.That(guide.Kind, Is.EqualTo(AimGuideKind.Blocked));
            Assert.That(guide.Origin + guide.Direction * guide.Length, Is.EqualTo(new Vector2(3f, 0f)));
            Assert.That(guide.Radius, Is.Zero);

            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = Vector2.right * 8f });
            Assert.That(_rig.Gear.Belt.Guide.Kind, Is.EqualTo(AimGuideKind.None));
        }

        [TestCase(5f, 2.5f)]
        [TestCase(8f, 8f)]
        public void AssistStickAim_CreatureAhead_UsesWebWindowAndStrength(float inputDegrees, float expectedDegrees)
        {
            _rig.AddCreature(Moth, 10f, 10f);
            var angle = inputDegrees * Mathf.Deg2Rad;
            var adjusted = _rig.Gear.Belt.AssistStickAim(Vector2.zero, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            Assert.That(Vector2.SignedAngle(Vector2.right, adjusted), Is.EqualTo(expectedDegrees).Within(1e-3f));
        }

        [Test]
        public void Aim_PointerGone_KeepsLastDirection()
        {
            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = new Vector2(0f, 3f) });
            _rig.Step(new PlayerCommand());

            Assert.That(_rig.Gear.Belt.Aim, Is.EqualTo(Vector2.up));
        }

        [Test]
        public void Rifle_TriggerPulled_FiresOnceEverySeventyFiveStepsUntilEmpty()
        {
            _rig.SelectSlot(2);

            _rig.Press();
            _rig.Hold(200);
            Assert.That(_rig.Shots, Has.Count.EqualTo(1), "Holding the trigger does not fire again.");

            _rig.Press(11 * 75);
            Assert.That(_rig.Shots, Has.Count.EqualTo(12));
            Assert.That(_rig.Gear.Belt.Ammo, Is.Zero);

            _rig.Hold(100);
            Assert.That(_rig.Shots, Has.Count.EqualTo(12));
            Assert.That(_rig.Notices, Is.Empty);

            _rig.Press();
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.no-ammo" }));
        }

        [Test]
        public void Rifle_SlotSwitched_KeepsAmmoAndCooldown()
        {
            _rig.AddCreature(Eel, 80f, 80f);
            _rig.SelectSlot(2);
            _rig.Press();

            _rig.SelectSlot(1);
            _rig.SelectSlot(2);
            Assert.That(_rig.Gear.Belt.Ammo, Is.EqualTo(11));
            Assert.That(_rig.Gear.Belt.CooldownRatio, Is.EqualTo(73f / 75f).Within(1e-4f));

            _rig.Press();
            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(1));
            Assert.That(_rig.Creatures.Hits[0].Amount, Is.EqualTo(16f));
        }

        [Test]
        public void Rifle_TargetOffScreen_PassesByUntilItIsSeen()
        {
            _rig.Dispose();
            var isSeen = false;
            _rig = new GearRig(
                equipment => equipment.Loadout = new[] { null, GameIds.PlasmaRifle, null, null },
                isOnScreen: _ => isSeen);
            _rig.AddCreature(Eel, 80f, 80f);
            _rig.SelectSlot(2);

            _rig.Press();
            Assert.That(_rig.Creatures.Hits, Is.Empty);
            _rig.Idle(75);
            isSeen = true;
            _rig.Press();

            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        public void Stasis_NormalAndImmuneTarget_StunsOrSaysWhy()
        {
            Reset(GameIds.StasisGun);
            var moth = _rig.AddCreature(Moth, 10f, 10f);

            _rig.Press();
            Assert.That(_rig.Creatures.Stuns.Single().Seconds, Is.EqualTo(3f));
            Assert.That(moth.Hp, Is.EqualTo(10f));

            _rig.AddCreature(GameIds.Boss, 24f, 24f, 3f, "anchor");
            _rig.Press(50);
            Assert.That(_rig.Creatures.Stuns, Has.Count.EqualTo(1));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.stasis-immune" }));
            Assert.That(_rig.Gear.Belt.Ammo, Is.EqualTo(4));
        }

        [Test]
        public void Drill_HeldOnNode_HitsEveryTwentyFiveSteps()
        {
            Reset(GameIds.MiningDrill);
            var node = _rig.AddNode(IronVein, new Vector2(2f, 0f));

            _rig.Hold(24);
            Assert.That(_rig.NodeHits, Is.Empty);
            Assert.That(_rig.Gear.Belt.BeamTargetId, Is.EqualTo(node.Id));

            _rig.Hold(201);
            Assert.That(_rig.NodeHits, Has.Count.EqualTo(9));
            Assert.That(_rig.NodeHits.Sum(hit => hit.Amount), Is.EqualTo(node.Definition.MaxDurability));
            Assert.That(_rig.Shots, Is.Empty);
        }

        [Test]
        public void Drill_ReleasedOrInterrupted_StartsTheHitOver()
        {
            Reset(GameIds.MiningDrill);
            _rig.AddNode(IronVein, new Vector2(2f, 0f));

            _rig.Hold(24);
            _rig.Idle();
            _rig.Hold(24);
            Assert.That(_rig.NodeHits, Is.Empty);

            _rig.Flyer.State = FlyerState.Stunned;
            _rig.Hold();
            Assert.That(_rig.NodeHits, Is.Empty);
        }

        [Test]
        public void Drill_WrongResource_NamesTheRightToolAndRepeatsAfterTwoSeconds()
        {
            Reset(GameIds.MiningDrill);
            _rig.AddNode(IceChunk, new Vector2(2f, 0f));

            _rig.Press();
            _rig.Hold(99);
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.need-tool(tool.TOL-605)" }));

            _rig.Hold();
            Assert.That(_rig.Notices, Has.Count.EqualTo(2));
            Assert.That(_rig.NodeHits, Is.Empty);
        }

        [TestCase(ThermalCutter, IceChunk)]
        [TestCase(SalvageCutter, "SLV-105")]
        public void Cutters_NeedNoOwnCode_AndCutTheirResource(string toolId, string nodeId)
        {
            Reset(toolId);
            _rig.AddNode(nodeId, new Vector2(2f, 0f));

            _rig.Hold(25);

            Assert.That(_rig.NodeHits.Single().Amount, Is.EqualTo(10f));
        }

        [Test]
        public void Hover_Creature_ShowsWhetherActiveToolWorks()
        {
            _rig.AddCreature(Eel, 80f, 80f);

            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = new Vector2(5.5f, 0f) });
            Assert.That(_rig.Gear.Belt.HoverTargetId, Is.EqualTo("c"));
            Assert.That(_rig.Gear.Belt.HoverVerdict.Reason.Key, Is.EqualTo("gear.tether-level"));

            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = new Vector2(5.5f, 0f), Slot = 2 });
            Assert.That(_rig.Gear.Belt.HoverVerdict.IsOk, Is.True);

            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = new Vector2(8f, 0f) });
            Assert.That(_rig.Gear.Belt.HoverTargetId, Is.Null);
        }

        [Test]
        public void EquipmentChanged_MidTrip_NewLevelAndToolApplyWithoutRefill()
        {
            _rig.SelectSlot(2);
            _rig.Press();
            _rig.Equipment.Levels[GameIds.PlasmaRifle] = 2;
            _rig.Equipment.Loadout[2] = GameIds.StasisGun;

            EventBus<EquipmentChangedEvent>.Publish(new EquipmentChangedEvent());

            Assert.That(_rig.Gear.Belt.Range, Is.EqualTo(11f));
            Assert.That(_rig.Gear.Belt.Ammo, Is.EqualTo(11));
            Assert.That(_rig.Gear.Belt.Slots[2], Is.EqualTo(GameIds.StasisGun));
        }

        private void Reset(string toolId)
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Loadout[1] = toolId);
            _rig.SelectSlot(2);
        }
    }
}
