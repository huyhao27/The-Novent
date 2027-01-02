using System.Collections.Generic;
using System.IO;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Storage;
using Novent.Tests.Gameplay.Chapter;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;
using CreatureTestWorld = Novent.Tests.Gameplay.Creatures.CreatureTestWorld;

namespace Novent.Tests.Gameplay.Expedition
{
    public class ExpeditionServiceTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private void Carry(string itemId, int quantity) => _rig.Cargo.ItemList.Add(new ItemAmount(itemId, quantity));

        private void End(TripOutcome outcome) => _rig.Requests.Send(new EndTripRequest { Outcome = outcome });

        [Test]
        public void Start_CallsParticipantsOnceAndReportsTheScene()
        {
            var arrivals = 0;
            EventBus<TripSceneChangedEvent>.Subscribe(e => arrivals += e.FromSceneId == null ? 1 : 0);
            _rig.Depart();
            Assert.That(arrivals, Is.EqualTo(1));
            _rig.EnterCinder();
            _rig.FlyHomeFromBelt();

            Assert.That(
                _rig.TripModules.Log, Is.EqualTo(new[] { "begin", "enter belt", "enter cinder", "enter belt", "end" }));
            Assert.That(_rig.TripModules.Trip.TripIndex, Is.EqualTo(1));
            Assert.That(_rig.TripModules.Trip.Seed, Is.EqualTo(47u));
        }

        [Test]
        public void Start_MooringRepaired_OneMapADayAndAnotherAfterSleeping()
        {
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomMooring);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Day.Set(1, DayPhase.Morning);
            _rig.Trip();
            var morning = _rig.TripModules.Trip.Seed;
            _rig.Trip();
            Assert.That(_rig.TripModules.Trip.Seed, Is.EqualTo(morning));
            _rig.Trip();
            Assert.That(_rig.TripModules.Trip.Seed, Is.EqualTo(morning));

            _rig.Sleep();
            _rig.Trip();

            Assert.That(_rig.TripModules.Trip.Seed, Is.Not.EqualTo(morning));
            Assert.That(morning, Is.Not.EqualTo(47u));
        }

        [Test]
        public void Start_Twice_IsRefused()
        {
            _rig.Depart();
            _rig.Requests.Send(new StartTripRequest());

            Assert.That(_rig.Expedition.Current.TripIndex, Is.EqualTo(1));
        }

        [Test]
        public void Start_EveningAfterFirstOrder_IsANightTrip()
        {
            _rig.Day.Set(1, DayPhase.Evening);
            _rig.Requests.Send(new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null);

            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Requests.Send(new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null, "the workshop is still broken");
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Trip();

            Assert.That(_rig.TripModules.Trip.IsNight, Is.True);
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Sleep));
        }

        [Test]
        public void Returned_EverythingGoesToStorage()
        {
            TripResult reported = null;
            EventBus<TripEndedEvent>.Subscribe(e => reported = e.Result);
            _rig.Depart();
            Carry("RES-101", 3);
            Carry("BPR-111", 1);
            _rig.Cargo.SpecimenList.Add(new Specimen { Id = "x", SpeciesId = "DL-G01", IsLive = true, Stars = 1 });
            _rig.FlyHome();

            Assert.That(reported.Outcome, Is.EqualTo(TripOutcome.Returned));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(3));
            Assert.That(_rig.Storage.Count("BPR-111"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Specimens[0].Id, Is.EqualTo("1-x"));
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));
            Assert.That(_rig.Expedition.Current, Is.Null);
        }

        [Test]
        public void Bottles_LeftOver_ComeBackOnlyFromAGoodTrip()
        {
            _rig.Give(new ItemAmount(GameIds.OxygenBottle, 4));
            _rig.Requests.Send(new SetBottlesRequest { Count = 2 });

            _rig.Depart();
            Assert.That(_rig.Storage.Count(GameIds.OxygenBottle), Is.EqualTo(2));
            _rig.Cargo.Bottles = 1;
            _rig.FlyHome();
            Assert.That(_rig.Storage.Count(GameIds.OxygenBottle), Is.EqualTo(3));

            _rig.Depart();
            _rig.RunOutOfOxygen();
            Assert.That(_rig.Storage.Count(GameIds.OxygenBottle), Is.EqualTo(1));
        }

        [Test]
        public void Returned_AfterAPodWasTowed_IsMarkedOnThatTripOnly()
        {
            TripResult result = null;
            void Remember(TripEndedEvent e) => result = e.Result;
            EventBus<TripEndedEvent>.Subscribe(Remember);
            try
            {
                _rig.Depart();
                EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent("pod"));
                _rig.FlyHome();
                Assert.That(result.HasRescued, Is.True);

                _rig.Depart();
                _rig.FlyHome();
                Assert.That(result.HasRescued, Is.False);
            }
            finally
            {
                EventBus<TripEndedEvent>.Unsubscribe(Remember);
            }
        }

        [Test]
        public void OutOfOxygen_SeveralThings_KeepsOneChosenUnitEvenAfterQuitting()
        {
            _rig.Depart();
            Carry("RES-101", 9);
            Carry(GameIds.BossCore, 1);
            _rig.Cargo.SpecimenList.Add(new Specimen { Id = "x", SpeciesId = "DL-G01", IsLive = true, Stars = 3 });
            _rig.RunOutOfOxygen();
            Assert.That(_rig.Storage.Items, Is.Empty);

            _rig = _rig.Reload();
            Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.True);
            Assert.That(_rig.Expedition.CheckDepart().Reason.Key, Is.EqualTo("station.choose-first"));

            _rig.Requests.Send(new KeepItemRequest { ItemId = GameIds.BossCore });
            _rig.Requests.Send(new KeepItemRequest { ItemId = "RES-102" });
            _rig.Requests.Send(new KeepItemRequest());
            Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.True, "none of these can be kept");

            _rig.Requests.Send(new KeepItemRequest { ItemId = "RES-101" });
            _rig.Requests.Send(new KeepItemRequest { SpecimenId = "1-x" });

            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Specimens, Is.Empty);
            Assert.That(_rig.Expedition.CheckDepart().IsOk, Is.True);
            Assert.That(_rig.Expedition.OxygenOf(PlayerId.Local).Amount, Is.Zero);
            _rig.Requests.Send(new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null);
        }

        [Test]
        public void OutOfOxygen_OneThing_WaitsForTheSelection()
        {
            _rig.Depart();
            Carry("RES-101", 9);
            _rig.RunOutOfOxygen();

            Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.True);
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero);

            _rig.Requests.Send(new KeepItemRequest { ItemId = "RES-101" });

            Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.False);
            Assert.That(_rig.Expedition.LastResult.KeptItemId, Is.EqualTo("RES-101"));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
        }

        [Test]
        public void Abandon_FromThePauseMenu_LosesEverythingAndThePhase()
        {
            _rig.Depart();
            Carry("RES-101", 9);
            End(TripOutcome.Abandoned);

            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.Abandoned));
            Assert.That(_rig.Storage.Items, Is.Empty);
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));
        }

        [Test]
        public void Reload_WhileOut_CountsAsAbandonedOnce()
        {
            _rig.Depart();
            Carry("RES-101", 9);

            _rig = _rig.Reload();
            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.Abandoned));
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));
            Assert.That(
                _rig.Texts.Get(_rig.Notices[0]), Is.EqualTo("Chuyến dở đã tính là thất bại. Giờ là pha Chiều"));

            _rig = _rig.Reload();
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));

            _rig.Depart();
            Assert.That(_rig.Expedition.Current.TripIndex, Is.EqualTo(2));
        }

        [Test]
        public void ReturnAndOutOfOxygen_InTheSameStep_GetsHome()
        {
            _rig.Depart();
            Carry("RES-101", 9);
            EventBus<OxygenDepletedEvent>.Publish(new OxygenDepletedEvent(PlayerId.Local));
            _rig.FlyHome();

            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.Returned));
        }

        [Test]
        public void ReturnRequest_FarFromAnyExit_IsRefused()
        {
            _rig.Depart();
            End(TripOutcome.Returned);
            _rig.Step();

            Assert.That(_rig.Expedition.Current, Is.Not.Null);
        }

        [Test]
        public void Crew_DeathAfterTwelveSeconds_TripWaitsForTheOtherPlayer()
        {
            var guest = DepartWithGuest();
            var dead = new List<PlayerId>();
            EventBus<PlayerSuffocatedEvent>.Subscribe(e => dead.Add(e.Player));
            _rig.Me.Oxygen = 0f;
            _rig.Step();

            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(12f));
            _rig.Expedition.Step(11.98f);
            Assert.That(dead, Is.Empty);
            _rig.Expedition.Step(0.02f);
            Assert.That(dead, Is.EqualTo(new[] { PlayerId.Local }));
            Assert.That(_rig.Expedition.Current, Is.Not.Null);

            _rig.Requests.Deliver(guest.Owner, new EndTripRequest { Outcome = TripOutcome.OutOfOxygen });
            _rig.Step();
            Assert.That(_rig.Expedition.Current, Is.Not.Null, "only the host tank can cause depletion");
            guest.Oxygen = 0f;
            _rig.Step();
            _rig.Expedition.Step(12f);

            Assert.That(dead, Is.EqualTo(new[] { PlayerId.Local, guest.Owner }));
            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.OutOfOxygen));
        }

        [Test]
        public void Crew_ScrapmawLoss_IsRecordedOnlyAfterTheLastFlyerRunsOut()
        {
            var guest = _rig.Session.Join(7);
            var creatures = new CreatureSystem(_rig.Content, _rig.Flyers, _rig.Story, () => _rig.Session,
                new CreaturesSettings(), BehaviorRegistry.CreateDefault(), _rig.Expedition.IsHome);
            _rig.Depart();
            creatures.BeginTrip(_rig.Expedition.Current);
            _rig.Expedition.AddParticipant(creatures);
            EventBus<TripEndedEvent>.Subscribe(e => creatures.RecordTripOutcome(e.Result.Outcome));
            creatures.EnterScene(CreatureTestWorld.Cinder());
            _rig.Me.Position = new Vector2(42f, 6f);
            creatures.Step(0.02f);
            Assert.That(creatures.Boss.IsFighting, Is.True);

            _rig.RunOutOfOxygen();
            Assert.That(creatures.Boss.IsFighting, Is.True);
            Assert.That(creatures.CaptureBossRetries().Losses, Is.Zero);

            _rig.Requests.Deliver(guest, new EndTripRequest { Outcome = TripOutcome.OutOfOxygen });
            _rig.Step();
            _rig.Step();
            Assert.That(creatures.CaptureBossRetries().Losses, Is.EqualTo(1));
        }

        [Test]
        public void Crew_DepartureCountSurvivesDisconnectAndIsSharedWithLateFollower()
        {
            var guest = _rig.Session.Join(7);
            _rig.Depart();
            _rig.Session.Leave(guest);
            var header = _rig.Expedition.ReadHeader();
            Assert.That(header.DepartureCrewCount, Is.EqualTo(2));

            _rig.Dispose();
            _rig = new ChapterRig();
            _rig.Session.IsHost = false;
            _rig.Expedition.Follow(header);
            Assert.That(_rig.Expedition.Current.DepartureCrewCount, Is.EqualTo(2));
        }

        [Test]
        public void Crew_Returned_BringsEveryonesCargo()
        {
            var guest = _rig.Session.Join(7);
            _rig.Depart();
            Carry("RES-101", 2);
            ((FakeCargo)_rig.Gear.CargoOf(guest)).ItemList.Add(new ItemAmount("RES-101", 3));
            _rig.FlyHome();
            Assert.That(_rig.Expedition.Current, Is.Not.Null, "the guest is still out");
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero);

            FlyHome(guest);

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(5));
        }

        [Test]
        public void Crew_HostHomeAndGuestDead_KeepsHostCargoAndOneGuestUnit()
        {
            var guest = _rig.Session.Join(7);
            _rig.Depart();
            Carry("RES-101", 2);
            ((FakeCargo)_rig.Gear.CargoOf(guest)).ItemList.Add(new ItemAmount("RES-101", 3));
            _rig.FlyHome();

            _rig.Flyers.TryGet(guest, out var flyer);
            flyer.Teleport(FakeTripMap.Outside);
            ((FakeFlyer)flyer).Oxygen = 0f;
            _rig.Step();
            Assert.That(flyer.SuffocationSeconds, Is.EqualTo(12f), "departure count still applies when a mate is home");
            _rig.Expedition.Step(12f);

            Assert.That(_rig.Expedition.Current, Is.Not.Null, "waits for the guest's choice");
            Assert.That(ReportOf(guest).IsAwaitingChoice, Is.True);
            Choose(guest, "RES-101");
            _rig.Step();

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.Returned));
            Assert.That(_rig.Expedition.LastResult.Items[0].Quantity, Is.EqualTo(2));
            Assert.That(ReportOf(guest).KeptItemId, Is.EqualTo("RES-101"));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(3));
        }

        [Test]
        public void Crew_HostDeadCanChooseBeforeGuestReturns()
        {
            var guest = DepartWithGuest();
            Carry("RES-101", 5);
            ((FakeCargo)_rig.Gear.CargoOf(guest.Owner)).ItemList.Add(new ItemAmount("RES-102", 3));
            Suffocate(_rig.Me);

            Assert.That(_rig.Expedition.IsFlying(PlayerId.Local), Is.False);
            Assert.That(_rig.Expedition.IsFlying(guest.Owner), Is.True);
            Assert.That(_rig.Expedition.PendingCrewChoice.IsAwaitingChoice, Is.True);
            Choose(PlayerId.Local, "RES-101");
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero);
            guest.Teleport(FakeTripMap.InCorridor);
            _rig.Requests.Deliver(guest.Owner, new EndTripRequest { Outcome = TripOutcome.Returned });
            _rig.Step();

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.OutOfOxygen));
            Assert.That(ReportOf(guest.Owner).Outcome, Is.EqualTo(TripOutcome.Returned));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("RES-102"), Is.EqualTo(3));
        }

        [Test]
        public void Crew_BothDead_RejectsOtherCargoAndDuplicateChoice()
        {
            var guest = DepartWithGuest();
            Carry("RES-101", 4);
            var cargo = (FakeCargo)_rig.Gear.CargoOf(guest.Owner);
            cargo.ItemList.Add(new ItemAmount("RES-102", 3));
            cargo.ItemList.Add(new ItemAmount("RES-103", 3));
            cargo.ItemList.Add(new ItemAmount(GameIds.BossCore, 1));
            Suffocate(_rig.Me, guest);

            Choose(guest.Owner, "RES-101");
            Choose(guest.Owner, GameIds.BossCore);
            Assert.That(ReportOf(guest.Owner).IsAwaitingChoice, Is.True);
            Choose(guest.Owner, "RES-102");
            Choose(guest.Owner, "RES-103");
            Choose(PlayerId.Local, "RES-101");
            _rig.Step();

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("RES-102"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("RES-103"), Is.Zero);
        }

        [Test]
        public void Crew_ChoiceDeadlineStartsWhenAllStopFlying_ThenKeepsHighestUnitPrice()
        {
            var guest = DepartWithGuest();
            Carry("RES-101", 10);
            Carry("RES-104", 2);
            Carry(GameIds.BossCore, 1);
            Suffocate(_rig.Me);
            _rig.Expedition.Step(20f);
            Assert.That(_rig.Expedition.PendingCrewChoice.IsAwaitingChoice, Is.True);
            guest.Teleport(FakeTripMap.InCorridor);
            _rig.Requests.Deliver(guest.Owner, new EndTripRequest { Outcome = TripOutcome.Returned });
            _rig.Step();
            _rig.Expedition.Step(14f);
            Assert.That(_rig.Expedition.Current, Is.Not.Null);

            _rig.Expedition.Step(1f);

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Expedition.LastResult.KeptItemId, Is.EqualTo("RES-104"));
            Assert.That(_rig.Storage.Count("RES-104"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero);
            Assert.That(_rig.Storage.Count(GameIds.BossCore), Is.Zero);
        }

        [Test]
        public void Crew_GuestCanResumeChoiceAfterReloadWithADifferentSeatId()
        {
            var guest = DepartWithGuest();
            ((FakeCargo)_rig.Gear.CargoOf(guest.Owner)).ItemList.Add(new ItemAmount("RES-102", 4));
            Suffocate(guest);
            Carry("RES-101", 3);
            _rig.FlyHome();
            _rig = _rig.Reload();
            var rejoined = _rig.Session.Join(9, "guest");

            Assert.That(ReportOf(rejoined).IsAwaitingChoice, Is.True);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(3));
            Choose(rejoined, "RES-102");
            _rig = _rig.Reload();

            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(3));
            Assert.That(_rig.Storage.Count("RES-102"), Is.EqualTo(1));
        }

        [Test]
        public void Crew_GuestLeaves_AutoKeepsOneFromTheirOwnCargo()
        {
            var guest = DepartWithGuest();
            var cargo = (FakeCargo)_rig.Gear.CargoOf(guest.Owner);
            cargo.ItemList.Add(new ItemAmount("RES-102", 8));
            cargo.ItemList.Add(new ItemAmount("RES-104", 2));
            _rig.Requests.Deliver(guest.Owner, new EndTripRequest { Outcome = TripOutcome.Abandoned });
            _rig.Session.Leave(guest.Owner);
            _rig.FlyHome();

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Storage.Count("RES-104"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("RES-102"), Is.Zero);
        }

        [Test]
        public void Crew_SyncShowsTheGuestOnlyTheirChoiceWhileHostIsStillFlying()
        {
            var guest = DepartWithGuest();
            Carry("RES-101", 2);
            ((FakeCargo)_rig.Gear.CargoOf(guest.Owner)).ItemList.Add(new ItemAmount("RES-102", 4));
            Suffocate(guest);

            var header = _rig.Expedition.ReadHeader();
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                _rig.Expedition.WriteSync(writer);
            }

            _rig.Dispose();
            _rig = new ChapterRig();
            _rig.Session.IsHost = false;
            _rig.Session.LocalPlayer = guest.Owner;
            _rig.Expedition.Follow(header);
            stream.Position = 0;
            using var reader = new BinaryReader(stream);
            _rig.Expedition.ReadSync(reader);

            Assert.That(_rig.Expedition.IsFlying(PlayerId.Local), Is.True);
            Assert.That(_rig.Expedition.IsFlying(guest.Owner), Is.False);
            var choice = _rig.Expedition.PendingCrewChoice;
            Assert.That(choice, Is.Not.Null);
            Assert.That(choice.Items, Is.EqualTo(new[] { new ItemAmount("RES-102", 4) }));
        }

        [Test]
        public void Solo_CargoChoiceNeverTimesOut()
        {
            _rig.Depart();
            Carry("RES-101", 4);
            Carry("RES-102", 3);
            _rig.RunOutOfOxygen();

            _rig.Expedition.Step(120f);

            Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.True);
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero);
            Assert.That(_rig.Storage.Count("RES-102"), Is.Zero);
        }

        private TripResult ReportOf(PlayerId player) =>
            _rig.Expedition.Capture().Reports.Find(report => report.Profile == _rig.Session.ProfileOf(player)).Result;

        private void Choose(PlayerId player, string item) =>
            _rig.Requests.Deliver(player, new KeepItemRequest
            {
                TripIndex = _rig.Expedition.Capture().TripIndex, ItemId = item
            });

        private void Suffocate(params FakeFlyer[] flyers)
        {
            foreach (var flyer in flyers)
            {
                flyer.Teleport(FakeTripMap.Outside);
                flyer.Oxygen = 0f;
            }
            _rig.Step();
            _rig.Expedition.Step(12f);
        }

        [Test]
        public void Crew_ShareConservesOxygen_PausesOnlyWhileThereIsFlow_AndRescues()
        {
            var donor = DepartWithGuest();
            _rig.Me.Oxygen = 0f;
            donor.Oxygen = 60f;
            _rig.Step();

            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            Assert.That(donor.Oxygen, Is.EqualTo(50f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(12f));

            donor.Position += Vector2.right * 2f;
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(11f));

            donor.Position = _rig.Me.Position + Vector2.right;
            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(2f);
            Assert.That(donor.Oxygen + _rig.Me.Oxygen, Is.EqualTo(60f));
            Assert.That(_rig.Me.IsSuffocating, Is.False);
            Assert.That(_rig.Me.ProtectionSeconds, Is.EqualTo(2f));
            _rig.Expedition.Step(2f);
            Assert.That(_rig.Me.ProtectionSeconds, Is.Zero);
        }

        [Test]
        public void Crew_ShareStopsAtDonorMinimum_ThenClockResumes()
        {
            var donor = DepartWithGuest();
            donor.Oxygen = 21f;
            _rig.Me.Oxygen = 0f;
            _rig.Step();

            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(1f);
            Assert.That(donor.Oxygen, Is.EqualTo(20f));
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(1f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(12f));

            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(1f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(11f));
        }

        [Test]
        public void Crew_RejectsDistantGuest_AndTwoSuffocatingPlayersCannotShare()
        {
            var donor = DepartWithGuest();
            _rig.Me.Oxygen = 0f;
            donor.Position = _rig.Me.Position + Vector2.right * 1.51f;
            _rig.Step();
            RequestShare(donor, _rig.Me);

            donor.Position = _rig.Me.Position;
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.Zero, "a refused request cannot start once the guest walks closer");

            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            donor.Oxygen = 0f;
            _rig.Step();
            RequestShare(donor, _rig.Me);
            RequestShare(_rig.Me, donor);
            _rig.Expedition.Step(1f);
            Assert.That(donor.Oxygen, Is.Zero);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            Assert.That(donor.SuffocationSeconds, Is.EqualTo(11f));
        }

        [Test]
        public void Crew_ConsciousPlayerReceivesOxygen_AndAHitBreaksTheShare()
        {
            var donor = DepartWithGuest();
            _rig.Me.Oxygen = 50f;
            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(1f);

            Assert.That(_rig.Me.Oxygen, Is.EqualTo(60f));
            Assert.That(donor.Oxygen, Is.EqualTo(90f));
            EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(donor.Owner, default));
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(60f));
        }

        [Test]
        public void Crew_DonorDisconnectBreaksFlow_AndDisconnectedSuffocationFreezes()
        {
            var guest = DepartWithGuest();
            _rig.Me.Oxygen = 0f;
            _rig.Step();
            RequestShare(guest, _rig.Me);
            _rig.Expedition.Step(1f);

            _rig.Session.Leave(guest.Owner);
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(11f));

            _rig.Session.Join(7, "guest");
            guest.Oxygen = 0f;
            _rig.Step();
            _rig.Session.Leave(guest.Owner);
            Assert.That(_rig.Expedition.IsFlying(guest.Owner), Is.False);
            Assert.That(_rig.Expedition.Capture().Crew.Find(member => member.Profile == "guest").HasFailed, Is.True);
        }

        [Test]
        public void Crew_SuffocatingGuest_RejoinsWithTheSameClock()
        {
            var guest = DepartWithGuest();
            guest.Oxygen = 0f;
            _rig.Step();
            _rig.Expedition.Step(2f);

            _rig.Session.Leave(guest.Owner);
            _rig.Expedition.Step(5f);
            Assert.That(guest.SuffocationSeconds, Is.EqualTo(10f));
            _rig.Session.Join(7, "guest");

            _rig.Expedition.Step(1f);
            Assert.That(guest.SuffocationSeconds, Is.EqualTo(9f));
            Assert.That(guest.Oxygen, Is.Zero);
        }

        [Test]
        public void Crew_GuestFallsSilent_ClockWaitsUntilTheSeatIsGivenUp()
        {
            var guest = DepartWithGuest();
            guest.Oxygen = 0f;
            _rig.Step();
            _rig.Expedition.Step(2f);

            guest.SilentSeconds = 5f;
            _rig.Expedition.Step(5f);
            Assert.That(guest.SuffocationSeconds, Is.EqualTo(10f));

            guest.SilentSeconds = 15f;
            _rig.Step();
            Assert.That(_rig.Expedition.IsFlying(guest.Owner), Is.False);
        }

        [Test]
        public void Crew_SuffocatingPlayerReachesCorridor_AndBringsAllCargo()
        {
            var guest = DepartWithGuest();
            Carry("RES-101", 4);
            _rig.Me.Oxygen = 0f;
            _rig.Step();
            Assert.That(_rig.Me.IsSuffocating, Is.True);

            _rig.Step(FakeTripMap.InCorridor);
            Assert.That(_rig.Expedition.IsHome(PlayerId.Local), Is.True);
            Assert.That(_rig.Storage.Count("RES-101"), Is.Zero, "settled when the whole crew is done");
            FlyHome(guest.Owner);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(4));
        }

        [Test]
        public void Crew_CaptureAndSync_PreservePartialOxygenAndSuffocationClock()
        {
            var donor = DepartWithGuest();
            _rig.Me.Oxygen = 0f;
            _rig.Step();
            _rig.Expedition.Step(2f);
            RequestShare(donor, _rig.Me);
            _rig.Expedition.Step(1f);

            var save = _rig.Capture();
            Assert.That(save.Expedition.Crew.Exists(member => member.Oxygen == 10f && member.SuffocationSeconds == 10f), Is.True);

            var header = _rig.Expedition.ReadHeader();
            using var bytes = new MemoryStream();
            using (var writer = new BinaryWriter(bytes, System.Text.Encoding.UTF8, true))
            {
                _rig.Expedition.WriteSync(writer);
            }
            _rig.Dispose();
            _rig = new ChapterRig();
            _rig.Session.IsHost = false;
            _rig.Expedition.Follow(header);
            bytes.Position = 0;
            using var reader = new BinaryReader(bytes);
            _rig.Expedition.ReadSync(reader);
            Assert.That(_rig.Me.Oxygen, Is.EqualTo(10f));
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(10f));
            _rig.Expedition.Step(12f);
            Assert.That(_rig.Me.SuffocationSeconds, Is.EqualTo(10f), "guests wait for the host clock");
        }

        [Test]
        public void Crew_ReloadAnAbandonedTrip_KeepsCargoThatWasAlreadyFlownHome()
        {
            DepartWithGuest();
            Carry("RES-101", 4);
            _rig.FlyHome();
            _rig = _rig.Reload();

            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Expedition.Capture().LastResult.Outcome, Is.EqualTo(TripOutcome.Abandoned));
            Assert.That(_rig.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.Returned));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(4));
        }

        private FakeFlyer DepartWithGuest()
        {
            var guest = _rig.Session.Join(7, "guest");
            _rig.Depart();
            _rig.Flyers.TryGet(guest, out var flyer);
            flyer.Teleport(_rig.Me.Position + Vector2.right);
            return (FakeFlyer)flyer;
        }

        private void RequestShare(FakeFlyer from, FakeFlyer to)
        {
            _rig.Requests.Deliver(from.Owner, new ShareOxygenRequest
            {
                TripIndex = _rig.Expedition.Current.TripIndex,
                Recipient = to.Owner.Value,
                IsHeld = true
            });
        }

        // The guest's flyer is put where the host's one came home.
        private void FlyHome(PlayerId guest)
        {
            _rig.Flyers.TryGet(guest, out var flyer);
            flyer.Teleport(_rig.Flyers.Local.Position);
            _rig.Requests.Deliver(guest, new EndTripRequest { Outcome = TripOutcome.Returned });
            _rig.Step();
        }

        [Test]
        public void Follow_OnAClient_JoinsAndLeavesTheHostsTrip()
        {
            _rig.Session.IsHost = false;

            _rig.Expedition.Follow(new TripHeader { IsRunning = true, TripIndex = 3, Seed = 9u, SceneId = SceneIds.Belt });

            Assert.That(_rig.Expedition.Current.TripIndex, Is.EqualTo(3));
            Assert.That(_rig.Expedition.Current.Seed, Is.EqualTo(9u));
            Assert.That(_rig.Expedition.IsRunning, Is.True, "a guest watches for its own way home");
            _rig.Step();
            Assert.That(_rig.Expedition.Elapsed, Is.Zero, "the host alone runs the clock");

            _rig.Expedition.Follow(new TripHeader { SceneId = "" });

            Assert.That(_rig.Expedition.Current, Is.Null);
        }

        [Test]
        public void Follow_HostEndedTheTrip_ClientGetsTheReport()
        {
            var ended = 0;
            EventBus<TripEndedEvent>.Subscribe(_ => ended++);
            _rig.Session.IsHost = false;
            _rig.Expedition.Follow(new TripHeader { IsRunning = true, TripIndex = 3, Seed = 9u, SceneId = SceneIds.Belt });

            _rig.Expedition.Follow(
                new TripHeader { SceneId = "", EndedTripIndex = 3, Outcome = (int)TripOutcome.Returned });

            Assert.That(ended, Is.EqualTo(1));
            Assert.That(_rig.Expedition.LastResult.TripIndex, Is.EqualTo(3));
            Assert.That(_rig.Expedition.Current, Is.Null);
        }

        [Test]
        public void Follow_OnAClient_OffersTheWayHomeOnceItHasBeenOut()
        {
            _rig.Session.IsHost = false;
            var trip = new TripHeader { IsRunning = true, TripIndex = 3, Seed = 9u, SceneId = SceneIds.Belt };
            _rig.Expedition.Follow(trip);

            _rig.Step(FakeTripMap.InCorridor);
            Assert.That(_rig.Prompts(FakeTripMap.InCorridor), Is.Empty, "not left yet");
            _rig.Step(FakeTripMap.Outside);
            _rig.Step(FakeTripMap.InCorridor);
            Assert.That(
                _rig.Prompts(FakeTripMap.InCorridor).Exists(option => option.Kind == InteractionKinds.Return), Is.True);

            trip.TripIndex = 4;
            _rig.Expedition.Follow(trip);
            Assert.That(_rig.Prompts(FakeTripMap.InCorridor), Is.Empty, "the next trip starts over");
        }

        [Test]
        public void Follow_OnAClient_KnowsWhoIsHome()
        {
            _rig.Session.IsHost = false;
            _rig.Expedition.Follow(new TripHeader { IsRunning = true, TripIndex = 3, Seed = 9u, SceneId = SceneIds.Belt });
            var bytes = new System.IO.MemoryStream();
            using (var writer = new System.IO.BinaryWriter(bytes, System.Text.Encoding.UTF8, true))
            {
                writer.Write(1);
                writer.Write(7UL);
                writer.Write(0);
                writer.Write(0);
            }

            bytes.Position = 0;
            _rig.Expedition.ReadSync(new System.IO.BinaryReader(bytes));

            Assert.That(_rig.Expedition.IsHome(new PlayerId(7)), Is.True);
            Assert.That(_rig.Expedition.IsHome(PlayerId.Local), Is.False);
        }

        [Test]
        public void ReadSync_TheLocalGuestIsHome_OffersNoSecondWayHome()
        {
            _rig.Session.IsHost = false;
            _rig.Expedition.Follow(new TripHeader { IsRunning = true, TripIndex = 3, Seed = 9u, SceneId = SceneIds.Belt });
            _rig.Step(FakeTripMap.Outside);
            _rig.Step(FakeTripMap.InCorridor);
            Assert.That(_rig.Prompts(FakeTripMap.InCorridor), Is.Not.Empty);
            var bytes = new System.IO.MemoryStream();
            using (var writer = new System.IO.BinaryWriter(bytes, System.Text.Encoding.UTF8, true))
            {
                writer.Write(1);
                writer.Write(PlayerId.Local.Value);
                writer.Write(0);
                writer.Write(0);
            }

            bytes.Position = 0;
            _rig.Expedition.ReadSync(new System.IO.BinaryReader(bytes));

            Assert.That(_rig.Prompts(FakeTripMap.InCorridor), Is.Empty);
        }

        [Test]
        public void Follow_OnTheHost_DoesNothing()
        {
            _rig.Expedition.Follow(new TripHeader { IsRunning = true, TripIndex = 3, SceneId = SceneIds.Belt });

            Assert.That(_rig.Expedition.Current, Is.Null);
        }

        [Test]
        public void Crew_GuestAbandons_TripGoesOn()
        {
            var guest = _rig.Session.Join(7);
            _rig.Depart();

            _rig.Requests.Deliver(guest, new EndTripRequest { Outcome = TripOutcome.Abandoned });

            Assert.That(_rig.Expedition.Current, Is.Not.Null);
        }
    }
}
