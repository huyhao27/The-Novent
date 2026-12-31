using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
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

        private void Upgrade(string id) => _rig.Requests.Send(new UpgradeRequest { UpgradeId = id });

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
            // Raw is enough: upgrades refine what is missing.
            _rig.Give(new ItemAmount("RES-101", 12), new ItemAmount("RES-105", 4));
            Upgrade("UPG-OXY-1");
            Assert.That(Reason("UPG-OXY-1"), Is.EqualTo("equipment.already-upgraded"));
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
