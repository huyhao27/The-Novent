using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Hazards;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Audio;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.Tests.Gameplay.Trade;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>What happens in the game → which sound.</summary>
    public class SoundTriggerTests
    {
        private static readonly PlayerId s_other = new(5);

        private FakeSounds _sounds;
        private FakeSpeech _speech;
        private FakePlace _place;
        private FakeFlyer _flyer;
        private FakeCreatures _creatures;
        private SoundWorld _world;
        private VoiceDirector _voice;
        private CueSettings _settings;
        private IDisposable _triggers;

        [SetUp]
        public void SetUp()
        {
            _sounds = new FakeSounds();
            _speech = new FakeSpeech();
            _place = new FakePlace();
            _flyer = new FakeFlyer();
            _creatures = new FakeCreatures();
            _settings = new CueSettings();
            _world = new SoundWorld
            {
                Flow = _place, Expedition = _place, Map = _place, Station = _place, Flyers = _flyer, Creatures = _creatures
            };
            _voice = new VoiceDirector(_speech, _settings, () => 0f);
        }

        [TearDown]
        public void TearDown()
        {
            _triggers?.Dispose();
            _triggers = null;
        }

        [Test]
        public void Flight_Thrusters_FollowTheOwnSpeedOnly()
        {
            var flight = Fly();
            _flyer.Velocity = Vector2.right * 5f;
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.ThrustLoop], Is.Zero);

            _flyer.OwnVelocity = Vector2.right * _settings.FullThrustSpeed;
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.ThrustLoop], Is.EqualTo(1f));

            _place.Trip = null;
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.ThrustLoop], Is.Zero);
        }

        [TestCase(100f, 0, 0)]
        [TestCase(40f, 1, 0)]
        [TestCase(20f, 2, 2)]
        [TestCase(5f, 3, 5)]
        public void Flight_Oxygen_SetsBreathAndBeeps(float oxygen, int breath, int beepsInThreeSeconds)
        {
            var flight = Fly();
            _flyer.Oxygen = oxygen;

            for (var i = 0; i < 29; i++)
            {
                flight.Step(0.1f);
            }

            Assert.That(_sounds.LoopVariants[SoundIds.AmbienceHelmetBreath], Is.EqualTo(breath));
            Assert.That(CountOf(SoundIds.OxyBeep), Is.EqualTo(beepsInThreeSeconds));
        }

        [Test]
        public void Flight_BrakeFromSpeed_IsHeardOnce()
        {
            var flight = Fly();
            _flyer.OwnVelocity = Vector2.right * 4f;
            flight.Step(0.02f);
            _flyer.IsBraking = true;
            flight.Step(0.02f);
            flight.Step(0.02f);

            Assert.That(CountOf(SoundIds.Brake), Is.EqualTo(1));
        }

        [Test]
        public void Flight_AnotherArea_IsHeardButNotTheFirst()
        {
            var flight = Fly();
            _flyer.Position = new Vector2(1f, 1f);
            flight.Step(0.02f);
            Assert.That(_sounds.Played, Is.Empty);

            _flyer.Position = new Vector2(11f, 1f);
            flight.Step(0.02f);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.ZoneCross }));
        }

        [TestCase("TOL-605", SoundIds.MineThermal)]
        [TestCase("TOL-606", SoundIds.MineSalvage)]
        public void Flight_BiteOfEachCutter_HasItsSound(string toolId, string soundId)
        {
            Fly();

            EventBus<NodeDamagedEvent>.Publish(new NodeDamagedEvent(PlayerId.Local, "n", toolId));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { soundId }));
        }

        [TestCase(GameIds.PlasmaTether, SoundIds.TetherFire)]
        [TestCase(GameIds.StasisGun, SoundIds.StasisFire)]
        [TestCase(GameIds.PlasmaRifle, SoundIds.RifleFire)]
        public void Flight_ShotOfEachTool_HasItsSound(string toolId, string soundId)
        {
            Fly();

            Fire(PlayerId.Local, toolId, null);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { soundId }));
        }

        [Test]
        public void Flight_SomeoneElse_IsNotHeard()
        {
            var flight = Fly();

            Fire(s_other, GameIds.PlasmaRifle, null);
            EventBus<PlayerDashedEvent>.Publish(new PlayerDashedEvent(s_other, Vector2.right));
            EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(s_other, new FlyerHit { OxygenDamage = 9f }));
            EventBus<LootCollectedEvent>.Publish(new LootCollectedEvent(s_other, "x", 1, false));
            flight.Step(0.02f);

            Assert.That(_sounds.Played, Is.Empty);
        }

        [Test]
        public void Flight_ShotAtTheClosedBoss_Clanks()
        {
            Fly();
            _creatures.Boss = new FakeBoss();

            Fire(PlayerId.Local, GameIds.PlasmaRifle, GameIds.Boss);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.RifleFire, SoundIds.BossArmorClank }));
        }

        [Test]
        public void Flight_Capture_SoundsByStarsAndNotAsAPickup()
        {
            var flight = Fly();
            EventBus<LootCollectedEvent>.Publish(new LootCollectedEvent(PlayerId.Local, "DL-G01", 1, true));
            EventBus<CreatureCapturedEvent>.Publish(
                new CreatureCapturedEvent(PlayerId.Local, "c1", new Specimen { Stars = 3 }, Vector2.zero));
            flight.Step(0.02f);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.CaptureSuccess }));
            Assert.That(_sounds.LastVariant, Is.EqualTo(2));
        }

        [Test]
        public void Flight_LootInOneFrame_IsOnePickup()
        {
            var flight = Fly();
            for (var i = 0; i < 3; i++)
            {
                EventBus<LootCollectedEvent>.Publish(new LootCollectedEvent(PlayerId.Local, "RES-1", 1, false));
            }
            flight.Step(0.02f);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.Pickup }));
        }

        [TestCase(1, "VO_EMB_03")]
        [TestCase(2, "VO_EMB_06")]
        public void Flight_OxygenWarning_IsSpoken(int level, string line)
        {
            Fly();

            EventBus<OxygenWarningEvent>.Publish(new OxygenWarningEvent(PlayerId.Local, level));

            Assert.That(_speech.Spoken, Is.EqualTo(new[] { line }));
        }

        [Test]
        public void Creatures_Roused_AlertOncePerSpecies()
        {
            var creatures = Listen();
            var first = new FakeCreature { Id = "a", SpeciesId = "DL-G02" };
            var second = new FakeCreature { Id = "b", SpeciesId = "DL-G02" };
            _creatures.All.Add(first);
            _creatures.All.Add(second);
            creatures.Step(0.02f);

            first.Mood = CreatureMood.Alert;
            second.Mood = CreatureMood.Fleeing;
            creatures.Step(0.02f);
            first.Mood = CreatureMood.Chasing;
            creatures.Step(0.02f);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.EnemyAlert }));
            Assert.That(_sounds.LastVariant, Is.EqualTo(1));
        }

        [Test]
        public void Creatures_Hit_SoundsBySpeciesAndNotTheLastOne()
        {
            Listen();
            var eel = new FakeCreature { SpeciesId = "DL-G05" };
            _creatures.All.Add(eel);

            EventBus<CreatureHitEvent>.Publish(new CreatureHitEvent("c1", 2f, Vector2.zero));
            Assert.That(_sounds.LastVariant, Is.EqualTo(3));
            eel.Hp = 0f;
            EventBus<CreatureHitEvent>.Publish(new CreatureHitEvent("c1", 2f, Vector2.zero));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.EnemyHit }));
        }

        [Test]
        public void Creatures_Boss_FightAnchorsAndCore()
        {
            var creatures = Listen();
            var boss = new FakeBoss { AnchorsLeft = 1 };
            _creatures.Boss = boss;
            creatures.Step(0.02f);
            Assert.That(_sounds.Played, Is.Empty);

            boss.IsFighting = true;
            creatures.Step(0.02f);
            boss.AnchorsLeft = 0;
            boss.IsCoreOpen = true;
            creatures.Step(0.02f);

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.EnemyAlert, SoundIds.AnchorBreak, SoundIds.BossPhase }));
            Assert.That(_sounds.Loops[SoundIds.CoreExposeLoop], Is.EqualTo(1f));
        }

        [TestCase(TripOutcome.Returned, SoundIds.ReturnStation)]
        [TestCase(TripOutcome.OutOfOxygen, SoundIds.ExpeditionFail)]
        [TestCase(TripOutcome.Abandoned, SoundIds.AirlockBreath)]
        public void Station_TripEnds_SoundsByOutcome(TripOutcome outcome, string soundId)
        {
            _triggers = new StationSounds(_world, _sounds, _settings);

            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult { Outcome = outcome }));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { soundId }));
        }

        [Test]
        public void Station_Night_HumIsLowUntilTheMorning()
        {
            var station = new StationSounds(_world, _sounds, _settings);
            _triggers = station;
            EventBus<SleepStartedEvent>.Publish(new SleepStartedEvent());
            station.Step(0.1f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceStationHum], Is.EqualTo(_settings.NightHum));

            EventBus<SleepEndedEvent>.Publish(new SleepEndedEvent());
            station.Step(0.1f);

            Assert.That(_sounds.Loops[SoundIds.AmbienceStationHum], Is.EqualTo(1f));
            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.DayEnd, SoundIds.AirlockBreath }));
        }

        [Test]
        public void Station_Footsteps_AreLouderWhenRunning()
        {
            _triggers = new StationSounds(_world, _sounds, _settings);

            EventBus<FootstepEvent>.Publish(new FootstepEvent(false));
            Assert.That(_sounds.LastVolume, Is.EqualTo(1f));
            EventBus<FootstepEvent>.Publish(new FootstepEvent(true));

            Assert.That(_sounds.LastVolume, Is.EqualTo(_settings.RunStepVolume));
            Assert.That(CountOf(SoundIds.Step), Is.EqualTo(2));
        }

        [Test]
        public void Station_Purchase_TakesThePlaceOfTheClick()
        {
            _triggers = new StationSounds(_world, _sounds, _settings);

            EventBus<ItemBoughtEvent>.Publish(new ItemBoughtEvent("x"));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.UiPurchaseDone }));
            Assert.That(_sounds.LastReplaced, Is.EqualTo(SoundIds.UiClick));
        }

        [Test]
        public void Port_ShipDocksAndLeavesUnserved()
        {
            var ship = new FakeShip { State = ShipState.Docking };
            var port = OpenPort(new FakePort { Ship = ship });
            ship.State = ShipState.Waiting;
            port.Step();
            ship.State = ShipState.Undocking;
            port.Step();

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.ShipDock, SoundIds.ShipLeft }));
        }

        [Test]
        public void Port_ShipServedInTheStepItLeaves_IsNotLost()
        {
            var ship = new FakeShip { State = ShipState.Waiting };
            var port = OpenPort(new FakePort { Ship = ship });
            EventBus<TradeShipServedEvent>.Publish(new TradeShipServedEvent(0, 0.1f));
            ship.State = ShipState.Undocking;
            port.Step();

            Assert.That(_sounds.Played, Has.No.Member(SoundIds.ShipLeft));
        }

        [Test]
        public void Port_FastServiceInARow_RaisesThePitch()
        {
            var port = OpenPort(new FakePort());
            for (var i = 0; i < 2; i++)
            {
                EventBus<TradeShipServedEvent>.Publish(new TradeShipServedEvent(0, 0.9f));
                EventBus<TradeShipLeftEvent>.Publish(new TradeShipLeftEvent(0));
                port.Step(0.31f);
            }
            Assert.That(_sounds.LastPitch, Is.EqualTo(1f + _settings.StreakPitch).Within(0.0001f));

            EventBus<TradeShipServedEvent>.Publish(new TradeShipServedEvent(0, 0.1f));
            EventBus<TradeShipLeftEvent>.Publish(new TradeShipLeftEvent(0));

            Assert.That(CountOf(SoundIds.ShipServed), Is.EqualTo(2));
        }

        [Test]
        public void Port_Machine_WorksFinishesAndOverheats()
        {
            var trade = new FakePort { JobProductKey = "CGO-1", JobProgress = 0.9f, Heat = 80f };
            var port = OpenPort(trade);
            Assert.That(_sounds.Loops[SoundIds.FabricatorLoop], Is.EqualTo(1f));
            Assert.That(_sounds.Loops[SoundIds.HeatWarning], Is.EqualTo(1f));

            trade.JobProgress = 0.1f;
            port.Step();
            trade.IsOverheated = true;
            port.Step();

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.ProductReady, SoundIds.MachineStop }));
            Assert.That(_sounds.Loops[SoundIds.FabricatorLoop], Is.Zero);
        }

        [Test]
        public void Port_PatienceRunsOut_IsSaidOnce()
        {
            var ship = new FakeShip { State = ShipState.Waiting };
            var port = OpenPort(new FakePort { Ship = ship });
            ship.Patience = 20f;
            port.Step();
            Assert.That(_sounds.Loops[SoundIds.DockTimer], Is.EqualTo(1f));
            _speech.IsSpeaking = false;
            _voice.Step(100f);
            port.Step();

            Assert.That(_speech.Spoken, Is.EqualTo(new[] { "VO_LIN_13" }));
        }

        [TestCase(UiCue.ConfirmBoxOpened, SoundIds.UiConfirmBoxOpen, SoundMixer.AnyVariant)]
        [TestCase(UiCue.TradeReportOpened, SoundIds.TradeSummary, SoundMixer.AnyVariant)]
        [TestCase(UiCue.Confirm, SoundIds.UiClick, 4)]
        [TestCase(UiCue.Back, SoundIds.UiClick, 5)]
        [TestCase(UiCue.Hover, SoundIds.UiClick, 3)]
        [TestCase(UiCue.HintShown, SoundIds.UiTutorialPop, SoundMixer.AnyVariant)]
        [TestCase(UiCue.NotEnoughTally, SoundIds.UiNotEnoughTally, SoundMixer.AnyVariant)]
        [TestCase(UiCue.PanelOpened, SoundIds.UiPanelOpen, SoundMixer.AnyVariant)]
        public void Ui_EachCue_HasItsSound(UiCue cue, string soundId, int variant)
        {
            _triggers = new UiSounds(_sounds, _settings);

            EventBus<UiCueEvent>.Publish(new UiCueEvent(cue));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { soundId }));
            Assert.That(_sounds.LastVariant, Is.EqualTo(variant));
        }

        [Test]
        public void Ui_PanelClosesBecauseTheTripStarts_IsNotHeard()
        {
            _triggers = new UiSounds(_sounds, _settings);

            EventBus<TripStartedEvent>.Publish(new TripStartedEvent(null));
            EventBus<UiCueEvent>.Publish(new UiCueEvent(UiCue.PanelClosed));
            Assert.That(_sounds.Played, Is.Empty);
            EventBus<UiCueEvent>.Publish(new UiCueEvent(UiCue.PanelClosed));

            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.UiPanelClose }));
        }

        [Test]
        public void Music_Song_FollowsThePlace()
        {
            var cues = Cues();
            Assert.That(cues.Look(false, false).Song, Is.EqualTo(MusicIds.Station));

            EventBus<DialogueLineShownEvent>.Publish(new DialogueLineShownEvent("UI-05", "VO_X"));
            Assert.That(cues.Look(false, true).Song, Is.Null, "waking up");
            EventBus<DialogueLineShownEvent>.Publish(new DialogueLineShownEvent(null, null));

            GoTo(SceneIds.Belt);
            Assert.That(cues.Look(false, false).Song, Is.EqualTo(MusicIds.Void));
            _creatures.Boss = new FakeBoss { IsFighting = true };
            Assert.That(cues.Look(false, false).Song, Is.Null, "boss");
            _creatures.Boss = null;
            GoTo(SceneIds.Cinder);
            Assert.That(cues.Look(false, false).Song, Is.Null, "Cinder");

            _place.Trip = null;
            _place.Scene = GameScene.MainMenu;
            Assert.That(cues.Look(false, false).Song, Is.Null, "main menu");
        }

        [Test]
        public void Music_Danger_IsAHunterNearby()
        {
            var cues = Cues();
            GoTo(SceneIds.Belt);
            var hunter = new FakeCreature { SpeciesId = "DL-G05", Position = Vector2.right * 5f };
            _creatures.All.Add(hunter);
            Assert.That(cues.Look(false, false).IsInDanger, Is.False);

            hunter.Mood = CreatureMood.Chasing;
            Assert.That(cues.Look(false, false).IsInDanger, Is.True);

            hunter.Position = Vector2.right * 50f;
            Assert.That(cues.Look(false, false).IsInDanger, Is.False);
        }

        [Test]
        public void SoundTable_KnowsEverySoundOnce()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var sound in SoundTable.All)
            {
                Assert.That(ids.Add(sound.Id), Is.True, sound.Id);
            }
            foreach (var field in typeof(SoundIds).GetFields())
            {
                Assert.That(ids, Has.Member((string)field.GetRawConstantValue()));
            }
        }

        private static void Fire(PlayerId player, string toolId, string hitId)
        {
            EventBus<ToolFiredEvent>.Publish(new ToolFiredEvent(player, toolId, Vector2.zero, Vector2.right, hitId));
        }

        private static Vector2[] Box(float x)
        {
            return new[] { new Vector2(x, 0f), new Vector2(x + 10f, 0f), new Vector2(x + 10f, 10f), new Vector2(x, 10f) };
        }

        private int CountOf(string id)
        {
            return _sounds.Played.FindAll(played => played == id).Count;
        }

        [Test]
        public void Flight_DrillNearby_StartsBeforeItsFirstBiteAndStopsWhenReleased()
        {
            var flight = Fly();
            var other = new FakeFlyer { Owner = s_other, Position = new Vector2(2f, 0f), IsDrilling = true };
            _flyer.Other = other;

            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.MineDrill], Is.Zero);
            other.HasDrillBitten = true;
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.MineDrill], Is.EqualTo(1f));
            other.IsDrilling = false;
            flight.Step(0.02f);

            Assert.That(_sounds.Loops[SoundIds.MineDrill], Is.Zero);
            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.MineDrillStart, SoundIds.MineDrillStop }));
        }

        [Test]
        public void Flight_NightOutsideAndCoreRoom_PlayOnlyInTheirAreas()
        {
            var flight = Fly();
            _place.Trip = new TripContext(1, 1u, DayPhase.Evening);
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceVoidNight], Is.EqualTo(1f));

            _place.Map = new MapScene { Id = SceneIds.Cinder, Zones = new[] { new MapZone("C6", null, Box(10f)) } };
            _flyer.Position = new Vector2(15f, 5f);
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceVoidNight], Is.Zero);
            Assert.That(_sounds.Loops[SoundIds.AmbienceCinderInterior], Is.EqualTo(1f));
            Assert.That(_sounds.Loops[SoundIds.AmbienceCoreHum], Is.EqualTo(1f));
            _flyer.Position = Vector2.zero;
            flight.Step(0.02f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceCoreHum], Is.Zero);
        }

        [Test]
        public void Flight_DashWithNoOxy_IsLocal()
        {
            Fly();
            EventBus<PlayerDashDeniedEvent>.Publish(new PlayerDashDeniedEvent(s_other));
            Assert.That(_sounds.Played, Is.Empty);

            EventBus<PlayerDashDeniedEvent>.Publish(new PlayerDashDeniedEvent(PlayerId.Local));
            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.DashNoOxy }));
        }

        [TestCase("H01", SoundIds.HazardWarnDebris)]
        [TestCase("H02", SoundIds.HazardWarnCable)]
        [TestCase("H03", SoundIds.HazardWarnPipe)]
        public void Flight_HazardWarnsInRange_AndHasASourceCooldown(string profileId, string sound)
        {
            var flight = Fly();
            _world.Hazards = new TestHazard(profileId);
            _flyer.Position = new Vector2(1f, 0f);
            flight.Step(0.02f);
            flight.Step(2f);

            Assert.That(CountOf(sound), Is.EqualTo(1));
            flight.Step(2.1f);
            flight.Step(0.02f);
            Assert.That(CountOf(sound), Is.EqualTo(2));
        }

        [Test]
        public void Flight_RecallEnds_HasSeparateCancelAndCompleteSounds()
        {
            Fly();
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult { Outcome = TripOutcome.Returned }));
            Assert.That(_sounds.Played, Is.Empty);

            EventBus<RecallCancelledEvent>.Publish(new RecallCancelledEvent(PlayerId.Local, Vector2.zero));
            EventBus<RecallCompletedEvent>.Publish(new RecallCompletedEvent(Vector2.zero));
            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.RecallCancel, SoundIds.RecallComplete }));
        }

        [Test]
        public void Station_RoomChanges_CrossfadeBothLayersAndDebounceDoors()
        {
            var station = new StationSounds(_world, _sounds, _settings);
            _triggers = station;
            EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(GameIds.RoomWorkshop));
            station.Step(0.1f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceRoomWorkshop], Is.EqualTo(1f));
            Assert.That(_sounds.Layers["workshop.2"], Is.EqualTo((1f, 0.83f, 0.6f)));

            EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(GameIds.RoomComms));
            station.Step(0.1f);
            Assert.That(_sounds.Loops[SoundIds.AmbienceRoomWorkshop], Is.Zero);
            Assert.That(_sounds.Layers["workshop.2"], Is.EqualTo((0f, 0.83f, 0.6f)));
            Assert.That(_sounds.Loops[SoundIds.AmbienceRoomComms], Is.EqualTo(1f));
            Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.RoomDoorOpen }));

            EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(null));
            Assert.That(_sounds.Played, Has.No.Member(SoundIds.RoomDoorClose));
            station.Step(1.5f);
            EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(GameIds.RoomComms));
            station.Step(1.5f);
            EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(null));
            Assert.That(CountOf(SoundIds.RoomDoorClose), Is.EqualTo(1));
        }

        [Test]
        public void Port_ServiceResult_HasDistinctSoundsForRechargeAndDiagnosis()
        {
            var port = OpenPort(new FakePort());
            EventBus<TradeProductTakenEvent>.Publish(new TradeProductTakenEvent(0));
            EventBus<TradeServiceMistakeEvent>.Publish(new TradeServiceMistakeEvent(0, ServiceKind.Recharge));
            EventBus<TradeServiceMistakeEvent>.Publish(new TradeServiceMistakeEvent(0, ServiceKind.Diagnosis));
            EventBus<TradeServiceDoneEvent>.Publish(new TradeServiceDoneEvent(0, ServiceKind.Hull, 5));
            port.Step();

            Assert.That(_sounds.Played, Is.EqualTo(new[]
            {
                SoundIds.ProductTake, SoundIds.RechargeSlip, SoundIds.DiagnosticWrong, SoundIds.ServiceComplete
            }));
        }

        [Test]
        public void Ui_ConfirmBoxPlaysLocallyWithoutPublishingToTheWorldRelay()
        {
            _triggers = new UiSounds(_sounds, _settings);
            var forwarded = new List<WorldSoundEvent>();
            EventBus<WorldSoundEvent>.Subscribe(forwarded.Add);
            try
            {
                EventBus<UiCueEvent>.Publish(new UiCueEvent(UiCue.ConfirmBoxOpened));
                Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.UiConfirmBoxOpen }));
                Assert.That(forwarded, Is.Empty);
            }
            finally
            {
                EventBus<WorldSoundEvent>.Unsubscribe(forwarded.Add);
            }
        }

        private sealed class TestHazard : IHazard, IHazards
        {
            public TestHazard(string profileId)
            {
                ProfileId = profileId;
                Active = new[] { this };
            }

            public string Id => ProfileId;
            public string ProfileId { get; }
            public HazardPhase Phase => ProfileId == "H01" ? HazardPhase.Active : HazardPhase.Warning;
            public float PhaseProgress => 0f;
            public Vector2 Start => Vector2.zero;
            public Vector2 End => Vector2.right * 10f;
            public Vector2 Position => Start;
            public Vector2 PreviousPosition => Start;
            public float HalfWidth => 1f;
            public Vector2 DriftVelocity => Vector2.right;
            public float WarningSeconds => 2f;
            public IReadOnlyList<IHazard> Active { get; }
            public float DistanceTo(Vector2 point) => Mathf.Abs(point.y);
            public Vector2 FlowAt(Vector2 point, float radius) => Vector2.zero;
        }

        private void GoTo(string sceneId)
        {
            _place.Scene = GameScene.Expedition;
            _place.Trip = new TripContext(1, 1u, default);
            _place.Map = new MapScene
            {
                Id = sceneId, Zones = new[] { new MapZone("Near", "", Box(0f)), new MapZone("Mid", "", Box(10f)) }
            };
        }

        private FlightSounds Fly()
        {
            GoTo(SceneIds.Belt);
            var flight = new FlightSounds(_world, _sounds, _voice, _settings);
            _triggers = flight;
            return flight;
        }

        private CreatureSounds Listen()
        {
            GoTo(SceneIds.Belt);
            var creatures = new CreatureSounds(_world, _sounds, _settings);
            _triggers = creatures;
            return creatures;
        }

        [TestCase(SoundIds.ShipDock, 0f)]
        [TestCase(SoundIds.OruEngine, 0f)]
        [TestCase(SoundIds.ShipWaiting, 0f)]
        [TestCase(SoundIds.ShipServed, 0f)]
        [TestCase(SoundIds.ShipLeft, 0f)]
        [TestCase(SoundIds.DockStuck, 0f)]
        [TestCase(SoundIds.DockReset, 0f)]
        [TestCase(SoundIds.ServiceRequest, 0f)]
        [TestCase(SoundIds.ServiceComplete, 0f)]
        [TestCase(SoundIds.DiagnosticWrong, 0f)]
        [TestCase(SoundIds.RechargeSlip, 0f)]
        [TestCase(SoundIds.ProductReady, 0f)]
        [TestCase(SoundIds.ProductTake, 0f)]
        [TestCase(SoundIds.MachineStop, 0f)]
        [TestCase(SoundIds.DeliveryAccepted, 0f)]
        [TestCase(SoundIds.DeliveryWrong, 0f)]
        [TestCase(SoundIds.TipChime, 0f)]
        [TestCase(SoundIds.FabricatorLoop, 0.12f)]
        [TestCase(SoundIds.CoolingVent, 0.06f)]
        [TestCase(SoundIds.HeatWarning, 0.12f)]
        [TestCase(SoundIds.WastePress, 0.06f)]
        [TestCase(SoundIds.RechargeLoop, 0.06f)]
        [TestCase(SoundIds.HullWeld, 0.06f)]
        [TestCase(SoundIds.DockTimer, 0.12f)]
        public void Port_ClientPlaysRelayedCueOnce_WithLiveSession(string cue, float fade)
        {
            _place.Scene = GameScene.Port;
            _world.Session = new GuestSession();
            var interactions = new FakeInteractions();
            interactions.SetActor(new FakeWalker());
            _world.Interactions = interactions;
            var ship = new FakeShip { State = ShipState.Docking };
            var trade = new FakePort { Stage = TradeStage.Tutorial, Ship = ship, JobProductKey = "CGO-1", Heat = 80f };
            _world.Trade = trade;
            var output = new FakeSoundOutput();
            output.Add(new SoundDef(cue, SoundGroup.Effects, 1f, 6), 2);
            var mix = new MixSettings { RepeatSeconds = 0f };
            using var director = new SoundDirector(_world, output, new FakeMusicOutput(),
                new MixLevels(mix), mix, new MusicSettings(), _settings, () => 0f);

            director.Step(0.02f, 0.02, null);
            ship.State = ShipState.Waiting;
            ship.Patience = 1f;
            director.Step(0.02f, 0.04, null);
            ship.State = ShipState.Undocking;
            trade.JobProductKey = null;
            trade.IsOverheated = true;
            trade.OrdersDelivered = 1;
            EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(cue, nameof(GameScene.Port), Vector2.zero,
                fadeSeconds: fade, variant: 1));
            director.Step(0.02f, 0.06, null);
            if (fade > 0f)
            {
                EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(cue, nameof(GameScene.Port), Vector2.zero,
                    fadeSeconds: fade));
                director.Step(0.02f, 0.08, null);
            }

            Assert.That(output.Started, Has.Count.EqualTo(1));
            Assert.That(output.Started[0].Variant, Is.EqualTo(fade > 0f ? 0 : 1));
        }

        [Test]
        public void Port_ClientSessionChimesFollowLocalEvents()
        {
            _world.Session = new GuestSession();
            var trade = new FakePort();
            OpenPort(trade);
            var forwarded = new List<WorldSoundEvent>();
            EventBus<WorldSoundEvent>.Subscribe(forwarded.Add);
            try
            {
                EventBus<TradeStartedEvent>.Publish(new TradeStartedEvent());
                trade.LastReport = new TradeReport();
                EventBus<TradeEndedEvent>.Publish(new TradeEndedEvent(0, 0, false));

                Assert.That(_sounds.Played, Is.EqualTo(new[] { SoundIds.SessionStart, SoundIds.SessionEnd }));
                Assert.That(forwarded, Is.Empty);
            }
            finally
            {
                EventBus<WorldSoundEvent>.Unsubscribe(forwarded.Add);
            }
        }

        private sealed class GuestSession : INetSession
        {
            public bool IsHost => false;
            public PlayerId LocalPlayer => s_other;
            public IReadOnlyList<PlayerId> Players { get; } = new[] { PlayerId.Local, s_other };
            public int WorldSeed => 7;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }
        }

        private PortSounds OpenPort(FakePort trade)
        {
            _place.Scene = GameScene.Port;
            _world.Trade = trade;
            var port = new PortSounds(_world, _sounds, _voice, _settings);
            _triggers = port;
            port.Step();
            return port;
        }

        private MusicCues Cues()
        {
            var settings = new MusicSettings();
            var cues = new MusicCues(_world, new MusicDirector(new FakeMusicOutput(), settings, () => 0f), settings);
            _triggers = cues;
            return cues;
        }
    }
}
