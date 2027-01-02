using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Expedition
{
    public sealed class StationOxygenTests
    {
        private ChapterRig _rig;
        private StationOxygenState Tank => _rig.Expedition.OxygenOf(PlayerId.Local);

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Pump_FromEmpty_TakesTwoSecondsAndKeepsPartialProgressForFree()
        {
            EmptyTank();
            Assert.That(_rig.Expedition.PumpFullSeconds, Is.EqualTo(2f));
            var tally = _rig.Storage.Tally;

            RequestPump(true);
            _rig.Expedition.Step(0.5f);
            RequestPump(false);
            _rig.Expedition.Step(0.5f);

            Assert.That(Tank.Amount, Is.EqualTo(Tank.Capacity / 4f).Within(0.001f));
            Assert.That(Tank.IsPumping, Is.False);
            RequestPump(true);
            _rig.Expedition.Step(1.49f);
            Assert.That(Tank.IsFull, Is.False);
            _rig.Expedition.Step(0.01f);

            Assert.That(Tank.IsFull, Is.True);
            Assert.That(Tank.IsPumping, Is.False);
            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(tally));
            Assert.That(_rig.Storage.Items, Is.Empty);
        }

        [Test]
        public void Prepare_ReleaseThenFinishAtNight_DepartsOnlyAtFull()
        {
            EmptyTank();
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Day.Set(1, DayPhase.Evening);

            _rig.Requests.Send(new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null);
            RequestPump(true, departWhenFull: true);
            _rig.Expedition.Step(1f);
            RequestPump(false, departWhenFull: true);
            Assert.That(Tank.Amount, Is.EqualTo(Tank.Capacity / 2f));
            Assert.That(_rig.Expedition.Current, Is.Null);

            RequestPump(true, departWhenFull: true);
            _rig.Expedition.Step(1f);
            Assert.That(_rig.Expedition.Current.IsNight, Is.True);
            Assert.That(Tank.IsFull, Is.True);
        }

        [Test]
        public void Return_ThenPhaseTradeRepairAndSleep_KeepTheAmount()
        {
            _rig.Depart();
            _rig.Me.Oxygen = 91f;
            _rig.FlyHome();
            Assert.That(Tank.Amount, Is.EqualTo(91f));

            _rig.Trade.IsOpen = true;
            RequestPump(true);
            Assert.That(Tank.IsPumping, Is.False);
            Assert.That(Tank.Amount, Is.EqualTo(91f));
            _rig.Trade.IsOpen = false;
            _rig.Give(_rig.RepairCost(GameIds.RoomMooring));
            _rig.Repair(GameIds.RoomMooring);
            Assert.That(_rig.Station.IsWorking(GameIds.RoomMooring), Is.True);
            _rig.Skip();
            _rig.Sleep();

            Assert.That(_rig.Day.Day, Is.EqualTo(2));
            Assert.That(Tank.Amount, Is.EqualTo(91f));
        }

        [TestCase(TripOutcome.Abandoned)]
        [TestCase(TripOutcome.OutOfOxygen)]
        public void FailedTrip_LeavesAnEmptyTankInTheSave(TripOutcome outcome)
        {
            _rig.Depart();
            RequestPump(true);
            Assert.That(Tank.IsPumping, Is.False);
            _rig.Requests.Send(new EndTripRequest { Outcome = outcome });
            _rig.Step();
            _rig = _rig.Reload();

            Assert.That(Tank.Amount, Is.Zero);
        }

        [Test]
        public void Save_WithoutOxygenStartsFull_AndPartialOxygenSurvivesReload()
        {
            var save = _rig.Capture();
            save.Expedition.Oxygen = null;
            _rig.Dispose();
            _rig = new ChapterRig(save);
            Assert.That(Tank.IsFull, Is.True);

            EmptyTank();
            RequestPump(true);
            _rig.Expedition.Step(1f);
            RequestPump(false);
            _rig = _rig.Reload();

            Assert.That(Tank.Amount, Is.EqualTo(Tank.Capacity / 2f));
            Assert.That(Tank.IsPumping, Is.False);
        }

        [Test]
        public void WorldSave_VersionOneWithoutTankAndVersionTwoWithZero_LoadDifferently()
        {
            var store = new MemorySaveStore();
            store.Write("world", "{\"version\":1,\"entries\":[{\"key\":\"expedition\",\"json\":\"{}\"}]}");
            var reader = new SaveService(store);
            Assert.That(reader.Load("world"), Is.True);
            Assert.That(reader.TryGet<ExpeditionSaveData>(ExpeditionSaveData.Key, out var old), Is.True);
            _rig.Expedition.Restore(old);
            Assert.That(Tank.IsFull, Is.True);

            EmptyTank();
            reader.Set(ExpeditionSaveData.Key, _rig.Expedition.Capture());
            reader.Save();
            Assert.That(reader.Load("world"), Is.True);
            Assert.That(reader.TryGet<ExpeditionSaveData>(ExpeditionSaveData.Key, out var updated), Is.True);
            _rig.Expedition.Restore(updated);
            Assert.That(Tank.Amount, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Upgrade_RaisesCapacityAndPreservesAbsoluteAmount(bool isPartial)
        {
            if (isPartial)
            {
                _rig.Depart();
                _rig.Me.Oxygen = 91f;
                _rig.FlyHome();
            }
            var before = Tank;
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            var upgrade = _rig.Content.Upgrades.Get("UPG-OXY-1");
            foreach (var item in _rig.Content.Recipes.Get(upgrade.CostRecipeId).Inputs)
            {
                _rig.Give(item);
            }
            _rig.Storage.AddTally(upgrade.Price);
            _rig.Requests.Send(new UpgradeRequest { UpgradeId = upgrade.Id });

            Assert.That(Tank.Capacity, Is.GreaterThan(before.Capacity));
            Assert.That(Tank.Amount, Is.EqualTo(before.Amount));
        }

        [Test]
        public void Crew_PumpsConcurrentlyAndRejoinKeepsSavedAmount()
        {
            var guest = _rig.Session.Join(7, "returning-player");
            Assert.That(_rig.Expedition.OxygenOf(guest).IsFull, Is.True);
            _rig.Depart();
            _rig.Me.Oxygen = 60f;
            _rig.Flyers.TryGet(guest, out var guestFlyer);
            ((FakeFlyer)guestFlyer).Oxygen = 120f;
            _rig.FlyHome();
            guestFlyer.Teleport(_rig.Flyers.Local.Position);
            _rig.Requests.Deliver(guest, new EndTripRequest { Outcome = TripOutcome.Returned });
            _rig.Step();

            RequestPump(true);
            _rig.Requests.Deliver(guest, new PumpOxygenRequest { IsPumping = true });
            _rig.Expedition.Step(0.5f);
            Assert.That(Tank.IsPumping, Is.True);
            Assert.That(_rig.Expedition.OxygenOf(guest).IsPumping, Is.True);
            var guestAmount = _rig.Expedition.OxygenOf(guest).Amount;
            Assert.That(guestAmount - Tank.Amount, Is.EqualTo(60f).Within(0.001f));

            _rig.Session.Leave(guest);
            _rig = _rig.Reload();
            guest = _rig.Session.Join(12, "returning-player");
            var other = _rig.Session.Join(13, "new-player");
            Assert.That(_rig.Expedition.OxygenOf(guest).Amount, Is.EqualTo(guestAmount));
            Assert.That(_rig.Expedition.OxygenOf(guest).IsPumping, Is.False);
            Assert.That(_rig.Expedition.OxygenOf(other).IsFull, Is.True);
        }

        [Test]
        public void Crew_OneReady_CannotDepartUntilTheOtherPlayerIsReady()
        {
            var guest = _rig.Session.Join(7);
            _rig.Depart();
            _rig.Me.Oxygen = 1f;
            _rig.Flyers.TryGet(guest, out var guestFlyer);
            ((FakeFlyer)guestFlyer).Oxygen = 1f;
            _rig.FlyHome();
            guestFlyer.Teleport(_rig.Flyers.Local.Position);
            _rig.Requests.Deliver(guest, new EndTripRequest { Outcome = TripOutcome.Returned });
            _rig.Step();

            RequestPump(true, departWhenFull: true);
            _rig.Expedition.Step(2f);
            Assert.That(_rig.Expedition.Current, Is.Null);
            _rig.Requests.Deliver(guest, new PumpOxygenRequest { IsPumping = true });
            _rig.Expedition.Step(2f);
            Assert.That(_rig.Expedition.OxygenOf(guest).IsFull, Is.True);
            Assert.That(_rig.Expedition.Current, Is.Null);

            _rig.Requests.Deliver(guest, new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Not.Null);
        }

        [Test]
        public void Crew_UnreadyOrDisconnected_UsesOnlyCurrentReadiness()
        {
            var guest = _rig.Session.Join(7);
            _rig.Requests.Send(new StartTripRequest());
            Assert.That(Tank.IsReadyToDepart, Is.True);
            Assert.That(_rig.Expedition.Current, Is.Null);

            RequestPump(false, departWhenFull: true);
            Assert.That(Tank.IsReadyToDepart, Is.False);
            _rig.Requests.Deliver(guest, new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null);
            _rig.Session.Leave(guest);
            Assert.That(_rig.Expedition.Current, Is.Null);

            guest = _rig.Session.Join(7);
            _rig.Requests.Send(new StartTripRequest());
            Assert.That(_rig.Expedition.Current, Is.Null);
            _rig.Session.Leave(guest);

            Assert.That(_rig.Expedition.Current, Is.Not.Null);
        }

        private void EmptyTank()
        {
            _rig.Depart();
            _rig.RunOutOfOxygen();
        }

        private void RequestPump(bool isPumping, bool departWhenFull = false)
        {
            _rig.Requests.Send(new PumpOxygenRequest { IsPumping = isPumping, DepartWhenFull = departWhenFull });
        }
    }
}
