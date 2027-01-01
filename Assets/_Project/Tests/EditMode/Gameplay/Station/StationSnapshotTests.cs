using System.Linq;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Station
{
    public class StationSnapshotTests
    {
        [Test]
        public void Apply_LateGuest_SeesCurrentStationAndOwnKit()
        {
            string stock;
            string inventory;
            string rooms;
            string equipment;
            var guest = new PlayerId(9);
            const string blueprint = "BPR-111";
            using (var host = new ChapterRig())
            {
                host.Session.Join(guest.Value, "guest");
                host.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
                host.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
                host.Give(new ItemAmount(blueprint, 1));
                host.Storage.AddTally(5000);
                host.Requests.Deliver(guest, new BuyRequest { EntryId = "SHP-06" });
                host.Give(host.Content.Recipes.Get(host.Content.Upgrades.Get("UPG-OXY-1").CostRecipeId).Inputs.ToArray());
                host.Requests.Deliver(guest, new UpgradeRequest { UpgradeId = "UPG-OXY-1" });
                host.Equipment.Grant(guest, GameIds.StasisGun);
                stock = StationStateSection<IShop>.Create(host.Shop.CaptureSnapshot, host.Shop.ApplySnapshot).Capture();
                inventory = StationStateSection<IStorage>.Create(host.Storage.Capture, host.Storage.Restore).Capture();
                rooms = StationStateSection<IStation>.Create(host.Station.CaptureSnapshot, host.Station.ApplySnapshot).Capture();
                equipment = StationStateSection<IEquipment>.Create(
                    host.Equipment.CaptureSnapshot, host.Equipment.ApplySnapshot).Capture();
            }

            using var client = new ChapterRig();
            client.Session.IsHost = false;
            client.Session.LocalPlayer = guest;
            StationStateSection<IShop>.Create(client.Shop.CaptureSnapshot, client.Shop.ApplySnapshot).Apply(stock);
            StationStateSection<IStation>.Create(client.Station.CaptureSnapshot, client.Station.ApplySnapshot).Apply(rooms);
            StationStateSection<IStorage>.Create(client.Storage.Capture, client.Storage.Restore).Apply(inventory);
            StationStateSection<IEquipment>.Create(
                client.Equipment.CaptureSnapshot, client.Equipment.ApplySnapshot).Apply(equipment);

            Assert.That(client.Shop.Remaining("SHP-06"), Is.EqualTo(1));
            Assert.That(client.Storage.Count(blueprint), Is.EqualTo(1));
            Assert.That(client.Storage.Tally, Is.EqualTo(5000 - client.Content.ShopEntries.Get("SHP-06").Price
                - client.Content.Upgrades.Get("UPG-OXY-1").Price));
            Assert.That(client.Station.IsWorking(GameIds.RoomWorkshop), Is.True);
            Assert.That(client.Equipment.LevelOf(SuitPart.Oxygen), Is.EqualTo(1));
            Assert.That(client.Equipment.LevelOf(GameIds.StasisGun), Is.EqualTo(1));
            Assert.That(client.Equipment.LevelOf(PlayerId.Local, GameIds.StasisGun), Is.Zero);
        }
    }
}
