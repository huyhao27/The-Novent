using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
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

        [TestCase(true)]
        [TestCase(false)]
        public void Buy_TwoPlayersWantLastUnit_OnePaysAndOtherSeesSoldOut(bool guestFirst)
        {
            _rig.Storage.AddTally(1000);
            Buy(Circuit);
            var entry = _rig.Content.ShopEntries.Get(Circuit);
            var before = _rig.Storage.Tally;
            var guest = _rig.Session.Join(7);
            var first = guestFirst ? guest : PlayerId.Local;
            var second = guestFirst ? PlayerId.Local : guest;
            var request = new BuyRequest { EntryId = Circuit };
            var observed = new List<(int Tally, int Items, int Remaining)>();
            EventBus<StorageChangedEvent>.Subscribe(_ => observed.Add(
                (_rig.Storage.Tally, _rig.Storage.Count(entry.ItemId), _rig.Shop.Remaining(Circuit))));

            _rig.Requests.Deliver(first, request);
            _rig.Requests.Deliver(second, request);

            Assert.That(observed, Is.EqualTo(new[] { (before - entry.Price, 2, 0) }));
            Assert.That(_rig.Notices.Exists(notice => notice.Key == "shop.sold-out"), Is.True);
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
