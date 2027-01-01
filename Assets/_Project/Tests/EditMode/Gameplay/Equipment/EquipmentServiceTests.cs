using System.Linq;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Equipment
{
    public class EquipmentServiceTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private void Upgrade(string id, bool canRefineMissing = false)
        {
            _rig.Requests.Send(new UpgradeRequest { UpgradeId = id, CanRefineMissing = canRefineMissing });
        }

        private void Place(int slot, string toolId)
        {
            _rig.Requests.Send(new SetLoadoutRequest { Slot = slot, ToolId = toolId });
        }

        private void PayFor(string upgradeId)
        {
            var upgrade = _rig.Content.Upgrades.Get(upgradeId);
            foreach (var input in _rig.Content.Recipes.Get(upgrade.CostRecipeId).Inputs)
            {
                _rig.Give(input);
            }
            _rig.Storage.AddTally(upgrade.Price);
        }

        [Test]
        public void NewWorld_HasTetherAndDrill()
        {
            Assert.That(
                _rig.Equipment.LoadoutOf(PlayerId.Local),
                Is.EqualTo(new[] { GameIds.PlasmaTether, GameIds.MiningDrill, null, null }));
            Assert.That(_rig.Equipment.SelectableTools, Is.EqualTo(new[] { GameIds.MiningDrill }));
        }

        [Test]
        public void StatsOf_EverySuitUpgrade_ChangesTheNumbers()
        {
            var before = _rig.Equipment.StatsOf(PlayerId.Local);
            Assert.That(
                (before.MaxOxygen, before.CargoGrams, before.MaxSpeed, before.DashCooldown, before.DamageMultiplier),
                Is.EqualTo((360f, 30000, 4.8f, 1.2f, 1f)));
            Assert.That(before.DistanceOxyReduction, Is.Zero);

            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            foreach (var id in new[] { "UPG-OXY-1", "UPG-BAG-1", "UPG-THR-1", "UPG-ENV-1" })
            {
                PayFor(id);
                Upgrade(id);
            }

            var after = _rig.Equipment.StatsOf(PlayerId.Local);
            Assert.That(
                (after.MaxOxygen, after.CargoGrams, after.MaxSpeed, after.DashCooldown, after.DamageMultiplier),
                Is.EqualTo((480f, 40000, 5.2f, 1.1f, 0.9f)));
            Assert.That(after.DistanceOxyReduction, Is.EqualTo(0.5f));
            Assert.That(_rig.Storage.Tally, Is.Zero);
            Assert.That(_rig.Storage.Items, Is.Empty);
        }

        [Test]
        public void CheckUpgrade_StepByStep_GivesTheNextReason()
        {
            string Reason(string id) => _rig.Equipment.CheckUpgrade(id).Reason.Key;

            Assert.That(Reason("UPG-STA-2"), Is.EqualTo("equipment.not-owned"));
            Assert.That(Reason(null), Is.EqualTo("equipment.not-owned"));
            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("workshop.broken"));
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("storage.need-tally"));
            _rig.Storage.AddTally(930);
            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("storage.not-enough"));
            _rig.Give(new ItemAmount("RES-101", 12), new ItemAmount("RES-105", 4));
            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("storage.not-enough"));
            Assert.That(_rig.Equipment.CheckUpgrade("UPG-OXY-1", true).IsOk, Is.True);
            Upgrade("UPG-OXY-1");
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(12));
            Assert.That(_rig.Storage.Count("RES-105"), Is.EqualTo(4));
            Assert.That(_rig.Storage.Tally, Is.EqualTo(930));

            Upgrade("UPG-OXY-1", true);

            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("equipment.already-upgraded"));
            Assert.That(_rig.Storage.Tally, Is.Zero);
            Assert.That(_rig.Storage.Items, Is.Empty);
        }

        [Test]
        public void Upgrade_ConfirmedRefining_ConsumesOnlyTheShortfall()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Storage.AddTally(930);
            _rig.Give(new ItemAmount("COM-101", 3), new ItemAmount("COM-105", 2), new ItemAmount("RES-101", 8));

            Upgrade("UPG-OXY-1", true);

            Assert.That(_rig.Equipment.LevelOf("Oxygen"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Tally, Is.Zero);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(5));
            Assert.That(_rig.Storage.Items.Count, Is.EqualTo(1));
        }

        [TestCase(929, 3)]
        [TestCase(930, 2)]
        public void Upgrade_ConfirmedButShortOfTallyOrRaw_LeavesEverything(int tally, int raw)
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Storage.AddTally(tally);
            _rig.Give(new ItemAmount("COM-101", 3), new ItemAmount("COM-105", 2), new ItemAmount("RES-101", raw));

            Upgrade("UPG-OXY-1", true);

            Assert.That(_rig.Equipment.LevelOf("Oxygen"), Is.Zero);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(tally));
            Assert.That(_rig.Storage.Count("COM-101"), Is.EqualTo(3));
            Assert.That(_rig.Storage.Count("COM-105"), Is.EqualTo(2));
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(raw));
        }

        [TestCase("UPG-THC-1", "TOL-605", 150)]
        [TestCase("UPG-SVC-1", "TOL-606", 150)]
        public void Upgrade_Cutter_OpensAfterFirstSuccessfulSale(string id, string toolId, int price)
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            PayFor(id);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(price));
            _rig.Sell(0, false);

            Assert.That(_rig.Equipment.CheckUpgrade(id).Reason.Key, Is.EqualTo("equipment.after-first-sale"));
            Upgrade(id, true);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(price));
            Assert.That(_rig.Equipment.Owns(toolId), Is.False);

            _rig.Sell(0, true);
            Upgrade(id);

            Assert.That(_rig.Equipment.LevelOf(toolId), Is.EqualTo(1));
            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local)[2], Is.EqualTo(toolId));
            Assert.That(_rig.Storage.Tally, Is.Zero);
            Assert.That(_rig.Storage.Items, Is.Empty);
        }

        [TestCase("UPG-STA-1", GameIds.StasisGun, "BPR-111", "BPR-112", 250)]
        [TestCase("UPG-RIF-1", GameIds.PlasmaRifle, "BPR-112", "BPR-111", 350)]
        public void Upgrade_Weapon_RequiresItsOwnBlueprintAndKeepsIt(
            string id, string toolId, string blueprint, string otherBlueprint, int price)
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            PayFor(id);
            _rig.Give(new ItemAmount(otherBlueprint, 1));
            Assert.That(_rig.Equipment.CheckUpgrade(id).Reason.Key, Is.EqualTo("workshop.need-blueprint"));
            Upgrade(id, true);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(price));
            Assert.That(_rig.Equipment.Owns(toolId), Is.False);

            _rig.Give(new ItemAmount(blueprint, 1));
            Upgrade(id);

            Assert.That(_rig.Equipment.LevelOf(toolId), Is.EqualTo(1));
            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local)[2], Is.EqualTo(toolId));
            Assert.That(_rig.Storage.Tally, Is.Zero);
            Assert.That(_rig.Storage.Items.Keys, Is.EquivalentTo(new[] { blueprint, otherBlueprint }));
        }

        [Test]
        public void Upgrade_GuestRequest_ChargesHostOnceAndFillsBuyersBelt()
        {
            var guest = _rig.Session.Join(7);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Give(new ItemAmount("BPR-111", 1));
            PayFor("UPG-STA-1");
            PayFor("UPG-STA-1");
            var request = new UpgradeRequest { UpgradeId = "UPG-STA-1" };
            EventBus<StorageChangedEvent>.Subscribe(_ => _rig.Requests.Deliver(guest, request));

            _rig.Requests.Deliver(guest, request);
            _rig.Requests.Deliver(guest, request);

            Assert.That(_rig.Storage.Tally, Is.EqualTo(250));
            Assert.That(_rig.Storage.Count("COM-103"), Is.EqualTo(2));
            Assert.That(_rig.Equipment.LoadoutOf(guest)[2], Is.EqualTo(GameIds.StasisGun));
            Assert.That(_rig.Equipment.LevelOf(guest, GameIds.StasisGun), Is.EqualTo(1));
            Assert.That(_rig.Equipment.LevelOf(PlayerId.Local, GameIds.StasisGun), Is.Zero);
        }

        [Test]
        public void Kit_ReturningProfileAndReload_RestoresItsOwnLevelsAndSlots()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Give(new ItemAmount("BPR-111", 1));
            PayFor("UPG-STA-1");
            var guest = _rig.Session.Join(7, "returning-profile");
            _rig.Requests.Deliver(guest, new UpgradeRequest { UpgradeId = "UPG-STA-1" });
            _rig.Requests.Deliver(guest, new SetLoadoutRequest { Slot = 3, ToolId = GameIds.StasisGun });

            _rig.Session.Leave(guest);
            var differentGuest = _rig.Session.Join(8, "another-profile");
            var returning = _rig.Session.Join(9, "returning-profile");

            Assert.That(_rig.Equipment.LevelOf(differentGuest, GameIds.StasisGun), Is.Zero);
            Assert.That(_rig.Equipment.LevelOf(returning, GameIds.StasisGun), Is.EqualTo(1));
            Assert.That(_rig.Equipment.LoadoutOf(returning)[3], Is.EqualTo(GameIds.StasisGun));

            _rig = _rig.Reload();
            returning = _rig.Session.Join(1, "returning-profile");
            Assert.That(_rig.Equipment.LevelOf(returning, GameIds.StasisGun), Is.EqualTo(1));
            Assert.That(_rig.Equipment.LoadoutOf(returning)[3], Is.EqualTo(GameIds.StasisGun));
            Assert.That(_rig.Equipment.LevelOf(PlayerId.Local, GameIds.StasisGun), Is.Zero);
        }

        [Test]
        public void Upgrade_OnClient_LeavesLocalStateUntouched()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            PayFor("UPG-OXY-1");
            _rig.Session.IsHost = false;

            Upgrade("UPG-OXY-1", true);

            Assert.That(_rig.Equipment.LevelOf("Oxygen"), Is.Zero);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(930));
            Assert.That(_rig.Storage.Count("COM-101"), Is.EqualTo(4));
            Assert.That(_rig.Storage.Count("COM-105"), Is.EqualTo(2));
        }

        [Test]
        public void Upgrade_BeltFull_KeepsSlotsAndMakesPurchaseSelectable()
        {
            _rig.Equipment.Grant("TOL-605");
            _rig.Equipment.Grant("TOL-606");
            var slots = _rig.Equipment.LoadoutOf(PlayerId.Local).ToArray();
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Give(new ItemAmount("BPR-111", 1));
            PayFor("UPG-STA-1");

            Upgrade("UPG-STA-1");

            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local), Is.EqualTo(slots));
            Assert.That(_rig.Equipment.SelectableTools, Has.Member(GameIds.StasisGun));
        }

        [Test]
        public void Upgrade_ChapterOneTracks_HaveOneStepBeyondEquipmentPurchase()
        {
            var tracks = _rig.Content.Upgrades.All.GroupBy(upgrade => upgrade.TargetId).ToArray();
            Assert.That(tracks.Length, Is.EqualTo(10));
            foreach (var track in tracks)
            {
                Assert.That(track.Count(upgrade => !upgrade.IsToolPurchase), Is.EqualTo(1), track.Key);
                foreach (var upgrade in track)
                {
                    Assert.That(upgrade.ToLevel, Is.EqualTo(upgrade.FromLevel + 1), upgrade.Id);
                }
            }
        }

        [Test]
        public void Grant_NewTool_GoesToTheFirstFreeSlotOnce()
        {
            _rig.Equipment.Grant(GameIds.StasisGun);
            _rig.Equipment.Grant(GameIds.StasisGun);

            Assert.That(
                _rig.Equipment.LoadoutOf(PlayerId.Local),
                Is.EqualTo(new[] { GameIds.PlasmaTether, GameIds.MiningDrill, GameIds.StasisGun, null }));
        }

        [Test]
        public void Grant_KeyItem_TakesNoSlot()
        {
            _rig.Equipment.Grant(GameIds.PowerKey);

            Assert.That(_rig.Equipment.Owns(GameIds.PowerKey), Is.True);
            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local), Has.No.Member(GameIds.PowerKey));
            Assert.That(_rig.Equipment.SelectableTools, Has.No.Member(GameIds.PowerKey));
        }

        [Test]
        public void SetLoadout_ToolAlreadyInAnotherSlot_Swaps()
        {
            _rig.Equipment.Grant(GameIds.StasisGun);

            Place(1, GameIds.StasisGun);

            Assert.That(
                _rig.Equipment.LoadoutOf(PlayerId.Local),
                Is.EqualTo(new[] { GameIds.PlasmaTether, GameIds.StasisGun, GameIds.MiningDrill, null }));
        }

        [Test]
        public void SetLoadout_InvalidRequests_ChangeNothing()
        {
            Place(0, GameIds.MiningDrill);
            Place(4, GameIds.MiningDrill);
            Place(2, GameIds.PlasmaRifle);
            Place(2, GameIds.PlasmaTether);

            Assert.That(
                _rig.Equipment.LoadoutOf(PlayerId.Local),
                Is.EqualTo(new[] { GameIds.PlasmaTether, GameIds.MiningDrill, null, null }));
        }

        [Test]
        public void SetLoadout_GuestChangesTheirs_HostKeepsOwn()
        {
            var guest = _rig.Session.Join(7);

            _rig.Requests.Deliver(guest, new SetLoadoutRequest { Slot = 1, ToolId = "" });

            Assert.That(_rig.Equipment.LoadoutOf(guest)[1], Is.Null);
            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local)[1], Is.EqualTo(GameIds.MiningDrill));
        }

        [Test]
        public void SetBottles_MoreThanStoredOrAllowed_IsRefused()
        {
            _rig.Requests.Send(new SetBottlesRequest { Count = 1 });
            Assert.That(_rig.Equipment.BottlesOf(PlayerId.Local), Is.Zero);

            _rig.Give(new ItemAmount(GameIds.OxygenBottle, 5));
            _rig.Requests.Send(new SetBottlesRequest { Count = 3 });
            Assert.That(_rig.Equipment.BottlesOf(PlayerId.Local), Is.Zero);

            _rig.Requests.Send(new SetBottlesRequest { Count = 2 });
            Assert.That(_rig.Equipment.BottlesOf(PlayerId.Local), Is.EqualTo(2));
        }

        [Test]
        public void PackBottles_TwoPlayersOneBottle_OnlyOneGetsIt()
        {
            var guest = _rig.Session.Join(7);
            _rig.Give(new ItemAmount(GameIds.OxygenBottle, 1));
            _rig.Requests.Send(new SetBottlesRequest { Count = 1 });
            _rig.Requests.Deliver(guest, new SetBottlesRequest { Count = 1 });

            _rig.Depart();

            Assert.That(_rig.Equipment.BottlesOf(PlayerId.Local), Is.EqualTo(1));
            Assert.That(_rig.Equipment.BottlesOf(guest), Is.Zero);
            Assert.That(_rig.Storage.Count(GameIds.OxygenBottle), Is.Zero);
        }

        [Test]
        public void Reload_KeepsLevelsLoadoutAndBottles()
        {
            _rig.Equipment.Grant(GameIds.StasisGun);
            _rig.Give(new ItemAmount(GameIds.OxygenBottle, 2));
            _rig.Requests.Send(new SetBottlesRequest { Count = 2 });
            Place(1, null);

            _rig = _rig.Reload();

            Assert.That(
                _rig.Equipment.LoadoutOf(PlayerId.Local),
                Is.EqualTo(new[] { GameIds.PlasmaTether, null, GameIds.StasisGun, null }));
            Assert.That(_rig.Equipment.BottlesOf(PlayerId.Local), Is.EqualTo(2));
        }
    }
}
