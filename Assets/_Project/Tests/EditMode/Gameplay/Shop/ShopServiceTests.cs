using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Shop;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Shop
{
    public class ShopServiceTests
    {
        private const string Valve = "SHP-01";
        private const string Circuit = "SHP-06";

        private ChapterRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new ChapterRig();
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private void Buy(string entryId) => _rig.Requests.Send(new BuyRequest { EntryId = entryId });

        [Test]
        public void Buy_DailyStockUsedUp_ComesBackNextDay()
        {
            _rig.Storage.AddTally(1000);
            Buy(Circuit);
            Buy(Circuit);
            Buy(Circuit);

            Assert.That(_rig.Storage.Count("RES-104"), Is.EqualTo(2));
            Assert.That(_rig.Storage.Tally, Is.EqualTo(880));
            Assert.That(_rig.Shop.CheckBuy(Circuit).Reason.Key, Is.EqualTo("shop.sold-out"));

            _rig = _rig.Reload();
            Assert.That(_rig.Shop.Remaining(Circuit), Is.Zero, "reloading does not restock");

            _rig.Day.Set(2, DayPhase.Morning);
            Assert.That(_rig.Shop.Remaining(Circuit), Is.EqualTo(2));
        }

        [Test]
        public void Valve_BoughtOnce_NeverComesBack()
        {
            _rig.Storage.AddTally(5000);
            Buy(Valve);
            Assert.That(_rig.Storage.Count(GameIds.Valve), Is.Zero, "not before the first order");
            Assert.That(_rig.Shop.Offers, Has.No.Member(_rig.Content.ShopEntries.Get(Valve)));

            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            Buy(Valve);
            Buy(Valve);
            _rig.Day.Set(2, DayPhase.Morning);

            Assert.That(_rig.Storage.Count(GameIds.Valve), Is.EqualTo(1));
            Assert.That(_rig.Shop.CheckBuy(Valve).Reason.Key, Is.EqualTo("shop.already-bought"));
        }

        [Test]
        public void CheckBuy_NotPossible_SaysWhy()
        {
            Assert.That(_rig.Shop.CheckBuy(Circuit).Reason.Key, Is.EqualTo("storage.need-tally"));
            Assert.That(_rig.Shop.CheckBuy("nope").Reason.Key, Is.EqualTo("shop.unknown"));
            Assert.That(_rig.Shop.CheckBuy(null).Reason.Key, Is.EqualTo("shop.unknown"));

            _rig.Dispose();
            _rig = new ChapterRig();
            Assert.That(_rig.Shop.CheckBuy(Circuit).Reason.Key, Is.EqualTo("shop.broken"));
        }
    }
}
