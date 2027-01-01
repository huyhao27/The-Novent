using System.Linq;
using NUnit.Framework;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Player;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    public class PlasmaTetherTests
    {
        private const string Moth = "DL-G01";
        private const string Ray = "DL-G02";
        private const string Krill = "DL-G04";
        private const string Eel = "DL-G05";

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

        // Step counts taken from the playable demo, the pressing step included.
        [TestCase(Moth, 10f, 1, 1f, 60)]
        [TestCase(Moth, 10f, 1, 0.35f, 60)]
        [TestCase(Moth, 10f, 2, 1f, 57)]
        [TestCase(Ray, 20f, 1, 0.9f, 125)]
        [TestCase(Ray, 20f, 1, 0.35f, 125)]
        [TestCase(Ray, 20f, 2, 0.6f, 119)]
        [TestCase(Krill, 10f, 1, 0.75f, 80)]
        [TestCase(Krill, 10f, 2, 1f, 76)]
        [TestCase(Eel, 80f, 2, 0.75f, 190)]
        public void Hold_ReadyCreature_CapturedAfterDemoSteps(string species, float maxHp, int level, float ratio, int steps)
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Levels[GameIds.PlasmaTether] = level);
            _rig.AddCreature(species, maxHp * ratio, maxHp);

            _rig.Press();
            _rig.Hold(steps - 2);
            Assert.That(_rig.Creatures.Captured, Is.Empty);
            Assert.That(_rig.Gear.Belt.CaptureProgress, Is.GreaterThan(0.95f));

            _rig.Hold();
            Assert.That(_rig.Creatures.Captured, Is.EqualTo(new[] { "c" }));
            Assert.That(_rig.Gear.Cargo.Specimens, Has.Count.EqualTo(1));
            Assert.That(_rig.Gear.Cargo.UsedGrams, Is.EqualTo(1250));
            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.False);
        }

        [TestCase(Ray, 20f, 1, 1f, "gear.not-weak")]
        [TestCase(Eel, 80f, 1, 0.5f, "gear.tether-level(2)")]
        [TestCase(Eel, 80f, 2, 0.9f, "gear.not-weak")]
        public void Fire_CreatureNotReady_DamagesAndSaysWhy(string species, float maxHp, int level, float ratio, string reason)
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Levels[GameIds.PlasmaTether] = level);
            var creature = _rig.AddCreature(species, maxHp * ratio, maxHp);

            _rig.Press();

            Assert.That(creature.Hp, Is.EqualTo(maxHp * ratio - 3f).Within(1e-4f));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { reason }));
            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.False);
            Assert.That(_rig.Resisted, Has.Count.EqualTo(reason == "gear.not-weak" ? 0 : 1));
        }

        [Test]
        public void Fire_PressedEveryStep_PulsesEveryFortySteps()
        {
            _rig.AddCreature(Eel, 80f, 80f);

            _rig.Press(161);

            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(5));
        }

        [Test]
        public void Hold_WithoutPress_DoesNotFire()
        {
            _rig.AddCreature(Moth, 10f, 10f);

            _rig.Hold(100);

            Assert.That(_rig.Shots, Is.Empty);
            Assert.That(_rig.Creatures.Hits, Is.Empty);
        }

        [Test]
        public void Fire_KillingPulse_LeavesDeadSpecimenAndNoBeam()
        {
            _rig.AddCreature(Moth, 3f, 10f);

            _rig.Press();

            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.False);
            Assert.That(_rig.Creatures.Holds, Is.Empty);
            Assert.That(_rig.Gear.Drops, Has.Count.EqualTo(1));
            Assert.That(_rig.Gear.Drops[0].Specimen.Value.IsLive, Is.False);
        }

        [Test]
        public void Fire_AgainOnHeldCreature_DamagesKeepsProgressWithoutShotEvent()
        {
            var ray = _rig.AddCreature(Ray, 14f, 20f);
            _rig.Press();
            _rig.Hold(39);
            var progress = _rig.Gear.Belt.CaptureProgress;

            _rig.Press();

            Assert.That(ray.Hp, Is.EqualTo(8f).Within(1e-4f));
            Assert.That(_rig.Gear.Belt.CaptureProgress, Is.GreaterThan(progress));
            Assert.That(_rig.Shots, Has.Count.EqualTo(1));
            Assert.That(_rig.Creatures.Holds, Has.Count.EqualTo(1));
        }

        [Test]
        public void Hold_LookingAwayAndBack_PausesProgressAndRefillsGraceAfterSteadyTime()
        {
            // 0.6 s of grace, 0.8 s steady to refill it, 2.5 s to capture.
            _rig.AddCreature(Ray, 14f, 20f);
            _rig.Press();
            _rig.Hold(24);
            Assert.That(_rig.Gear.Belt.CaptureProgress, Is.EqualTo(0.2f).Within(1e-4f));

            _rig.HoldAt(new Vector2(5f, 5f), 10);
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);
            Assert.That(_rig.Gear.Belt.CaptureProgress, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(_rig.Gear.Belt.BeamGrace, Is.EqualTo(0.4f / 0.6f).Within(1e-3f));

            _rig.Hold(30);
            Assert.That(_rig.Gear.Belt.CaptureProgress, Is.EqualTo(0.44f).Within(1e-4f));
            Assert.That(_rig.Gear.Belt.BeamGrace, Is.EqualTo(0.4f / 0.6f).Within(1e-3f));

            _rig.Hold(10);
            Assert.That(_rig.Gear.Belt.BeamGrace, Is.EqualTo(1f));
        }

        [Test]
        public void Hold_TriggerReleasedForWholeGrace_CreatureEscapesOnce()
        {
            var ray = _rig.AddCreature(Ray, 14f, 20f);
            _rig.Press();

            _rig.Idle(29);
            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.True);
            _rig.Idle();

            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.False);
            Assert.That(_rig.Escapes.Single().CreatureId, Is.EqualTo("c"));
            Assert.That(_rig.Creatures.Holds.Select(hold => hold.IsHeld), Is.EqualTo(new[] { true, false }));
            Assert.That(ray.Hp, Is.EqualTo(11f).Within(1e-4f));
        }

        [Test]
        public void Hold_CreatureOutOfRangeOrBehindWall_Slips()
        {
            var moth = _rig.AddCreature(Moth, 10f, 10f);
            _rig.Press();

            moth.Position = new Vector2(8.1f, 0f);
            _rig.Hold();
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);

            moth.Position = new Vector2(7.9f, 0f);
            _rig.Hold();
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.False);

            _rig.Geometry.WallX = 3f;
            _rig.Hold();
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);
        }

        [Test]
        public void Hold_CloseCreature_BodyWiderThanToleranceStillCounts()
        {
            var moth = _rig.AddCreature(Moth, 10f, 10f, 1f);
            moth.HitRadius = 0.5f;
            _rig.Press();

            // 28 degrees off: past the 20 allowed, inside the 30 the body covers.
            _rig.HoldAt(new Vector2(Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad)) * 10f);
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.False);

            _rig.HoldAt(new Vector2(Mathf.Cos(32f * Mathf.Deg2Rad), Mathf.Sin(32f * Mathf.Deg2Rad)) * 10f);
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);
        }

        [Test]
        public void Hold_OtherSlotSelected_SlipsButStaysVisible()
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.Loadout[1] = GameIds.MiningDrill);
            _rig.AddCreature(Moth, 10f, 10f);
            _rig.Press();

            _rig.SelectSlot(2);

            Assert.That(_rig.Gear.Belt.ActiveToolId, Is.EqualTo(GameIds.MiningDrill));
            Assert.That(_rig.Gear.Belt.BeamTargetId, Is.EqualTo("c"));
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void HitLanded_InterruptFlagDecidesEscape(bool interruptsCapture, int escapes)
        {
            _rig.AddCreature(Moth, 10f, 10f);
            _rig.Press();

            EventBus<PlayerHitEvent>.Publish(
                new PlayerHitEvent(PlayerId.Local, new FlyerHit { InterruptsCapture = interruptsCapture }));

            Assert.That(_rig.Escapes, Has.Count.EqualTo(escapes));
            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.EqualTo(!interruptsCapture));
        }

        [Test]
        public void Step_Reeling_NoNewShotButBeamHolds()
        {
            _rig.AddCreature(Moth, 10f, 10f);
            _rig.Press();
            _rig.Flyer.State = FlyerState.Stunned;
            _rig.Press(45);

            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(1));
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.False);

            _rig.Flyer.CanInteract = false;
            _rig.Press();
            Assert.That(_rig.Gear.Belt.IsBeamSlipping, Is.True);
        }

        [Test]
        public void Hold_NeverTouchesFlyerSpeed()
        {
            _rig.AddCreature(Moth, 10f, 10f);

            _rig.Press();
            _rig.Hold(70);

            Assert.That(_rig.Flyer.SpeedChanges, Is.Zero);
        }

        [Test]
        public void Capture_CargoTooFull_SpecimenDropsWhereItWas()
        {
            _rig.Dispose();
            _rig = new GearRig(equipment => equipment.CargoGrams = 1249);
            _rig.AddCreature(Moth, 10f, 10f);

            _rig.Press();
            _rig.Hold(59);

            Assert.That(_rig.Gear.Cargo.Specimens, Is.Empty);
            Assert.That(_rig.Gear.Drops.Single().Specimen.Value.IsLive, Is.True);
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.cargo-full" }));
        }

        [Test]
        public void Fire_CreatureHeldByTeammate_OnlyDamages()
        {
            var moth = _rig.AddCreature(Moth, 10f, 10f);
            moth.Mood = CreatureMood.Struggling;

            _rig.Press();

            Assert.That(moth.Hp, Is.EqualTo(7f).Within(1e-4f));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.held-by-other" }));
            Assert.That(_rig.Creatures.Holds, Is.Empty);
        }

        [Test]
        public void CheckTether_CrewResistanceScale_CanMakeTetherTooWeak()
        {
            var capture = GearRig.Content.Creatures.Get(Ray).Capture;
            var tether = GearRig.Content.Weapon(GameIds.PlasmaTether, 1);

            Assert.That(CaptureRules.CheckTether(capture, tether, 0.7f, 1f).IsOk, Is.True);
            Assert.That(CaptureRules.CheckTether(capture, tether, 0.7f, 1.5f).IsOk, Is.False);
        }

        [TestCase(1, 100f, true)]
        [TestCase(2, 87.5f, true)]
        [TestCase(2, 87.6f, false)]
        public void Hover_UsesDepartureCrewResistanceFromTheTable(int departureCrewCount, float hp, bool canCapture)
        {
            _rig.Dispose();
            var tables = ProjectContent.Read("Tables", "*.csv");
            // A level-one shot can just hold a 7.5-resistance moth at the 1.15 multiplier.
            tables["EquipmentLevelStats"] = tables["EquipmentLevelStats"]
                .Replace("tether_lv1,TOL-601,1,3,0.8,7,15,", "tether_lv1,TOL-601,1,3,0.8,7,8.625,");
            _rig = new GearRig(departureCrewCount: departureCrewCount, content: new ContentDatabase(tables));
            _rig.AddCreature(Moth, hp, 100f);

            _rig.Step(new PlayerCommand { IsAiming = true, AimPoint = new Vector2(5.5f, 0f) });

            Assert.That(_rig.Gear.Belt.HoverTargetId, Is.EqualTo("c"));
            Assert.That(_rig.Gear.Belt.HoverVerdict.IsOk, Is.EqualTo(canCapture));
        }

        [Test]
        public void Fire_ShieldedBossCore_CountsAsAHitWithoutDamage()
        {
            var core = _rig.AddCreature(GameIds.Boss, 72f, 72f);
            core.IsTargetable = false;

            _rig.Press();
            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(1));
            Assert.That(core.Hp, Is.EqualTo(72f));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.shielded" }));

            core.IsTargetable = true;
            _rig.Press(40);
            Assert.That(core.Hp, Is.EqualTo(69f).Within(1e-4f));
            Assert.That(_rig.Creatures.Holds, Is.Empty);
        }

        [TestCase(2f)]
        [TestCase(3.5f)]
        [TestCase(5f)]
        public void Hold_AimedAtAnyPartOfATentacle_RepeatsAtTheTetherInterval(float x)
        {
            var anchor = _rig.AddCreature(GameIds.Boss, 27f, 27f, id: "BS-1:NEO-N");
            anchor.Position = new Vector2(5f, 2f);
            anchor.HitSegmentEnd = new Vector2(2f, 2f);

            _rig.HoldAt(new Vector2(x, 2f), 40);
            Assert.That(anchor.Hp, Is.EqualTo(24f));
            _rig.HoldAt(new Vector2(x, 2f));
            Assert.That(anchor.Hp, Is.EqualTo(21f));
            Assert.That(_rig.Shots.All(shot => shot.HitId == anchor.Id), Is.True);
            Assert.That(_rig.Creatures.Holds, Is.Empty);
        }

        [Test]
        public void Hold_OverTheBossThenARegularCreature_StopsFiring()
        {
            var core = _rig.AddCreature(GameIds.Boss, 72f, 72f);
            _rig.AddCreature(Moth, 10f, 10f, id: "moth").Position = new Vector2(0f, 5f);
            _rig.Hold(41);
            _rig.HoldAt(Vector2.up * 5f, 80);

            Assert.That(core.Hp, Is.EqualTo(66f));
            Assert.That(_rig.Creatures.Hits, Has.Count.EqualTo(2));
        }

        [Test]
        public void Fire_WallInFront_Misses()
        {
            _rig.AddCreature(Moth, 10f, 10f);
            _rig.Geometry.WallX = 3f;

            _rig.Press();

            Assert.That(_rig.Creatures.Hits, Is.Empty);
            Assert.That(_rig.Shots.Single().HitId, Is.Null);
        }

        [Test]
        public void EnterScene_WhileHolding_LetsGo()
        {
            _rig.AddCreature(Moth, 10f, 10f);
            _rig.Press();

            _rig.Gear.EnterScene(_rig.Scene);

            Assert.That(_rig.Gear.Belt.IsBeamActive, Is.False);
            Assert.That(_rig.Creatures.Holds.Last().IsHeld, Is.False);
            Assert.That(_rig.Escapes, Is.Empty);
        }
    }
}
