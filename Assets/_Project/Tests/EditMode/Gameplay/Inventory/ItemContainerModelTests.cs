using Novent.Gameplay.Inventory;
using Novent.Gameplay.Shared.Inventory;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Inventory
{
    public class ItemContainerModelTests
    {
        private ItemVolumeTable _volumes;

        [SetUp]
        public void SetUp()
        {
            _volumes = new ItemVolumeTable(new[]
            {
                new ItemVolumeEntry("RES-101", 1, "Hull Shard"),
                new ItemVolumeEntry("RES-103", 2, "Meteoric Iron Ore"),
                new ItemVolumeEntry("CON-101", 5, "Heavy Canister"),
                new ItemVolumeEntry("CLU-101", 0, "Clue")
            });
        }

        [Test]
        public void TryAdd_SameItemType_MergesIntoSingleStackAndSumsVolume()
        {
            var bag = new ItemContainerModel(_volumes, 80);

            Assert.That(bag.TryAdd("RES-103", 3, out var first), Is.True);
            Assert.That(bag.TryAdd("RES-103", 2, out var second), Is.True);

            Assert.That(first, Is.EqualTo(3));
            Assert.That(second, Is.EqualTo(5));
            Assert.That(bag.Items, Has.Count.EqualTo(1));
            Assert.That(bag.Items[0].ItemId, Is.EqualTo("RES-103"));
            Assert.That(bag.Items[0].Amount, Is.EqualTo(5));
            Assert.That(bag.GetCount("RES-103"), Is.EqualTo(5));
            Assert.That(bag.UsedVolume, Is.EqualTo(10));
        }

        [Test]
        public void TryAdd_ExactCapacity_Succeeds()
        {
            var bag = new ItemContainerModel(_volumes, 10);

            Assert.That(bag.TryAdd("RES-103", 5, out var count), Is.True);
            Assert.That(count, Is.EqualTo(5));
            Assert.That(bag.UsedVolume, Is.EqualTo(10));
        }

        [Test]
        public void TryAdd_ExceedingCapacity_RejectsAllOrNothingWithoutRaisingChanged()
        {
            var bag = new ItemContainerModel(_volumes, 10);
            bag.TryAdd("RES-103", 3, out _); // 6 Khoi used, 4 left
            var changedCount = 0;
            bag.Changed += () => changedCount++;

            var added = bag.TryAdd("RES-103", 3, out var newAmount); // needs 6 Khoi

            Assert.That(added, Is.False);
            Assert.That(newAmount, Is.EqualTo(3));
            Assert.That(bag.GetCount("RES-103"), Is.EqualTo(3));
            Assert.That(bag.UsedVolume, Is.EqualTo(6));
            Assert.That(changedCount, Is.EqualTo(0));
        }

        [Test]
        public void TryAdd_UnknownItem_Rejected()
        {
            var bag = new ItemContainerModel(_volumes, 80);

            var added = bag.TryAdd("UNKNOWN-999", 1, out var count);

            Assert.That(added, Is.False);
            Assert.That(count, Is.EqualTo(0));
            Assert.That(bag.Items, Is.Empty);
        }

        [Test]
        public void TryAdd_ZeroVolumeItem_RejectedInBagButAcceptedInStorageEvenWhenCapped()
        {
            var bag = new ItemContainerModel(_volumes, 80, allowZeroVolume: false);
            var unlimitedStorage = new ItemContainerModel(_volumes, 0, allowZeroVolume: true);
            var cappedStorage = new ItemContainerModel(_volumes, 50, allowZeroVolume: true);

            Assert.That(bag.TryAdd("CLU-101", 1, out _), Is.False);
            Assert.That(unlimitedStorage.TryAdd("CLU-101", 2, out var unlimitedCount), Is.True);
            Assert.That(unlimitedCount, Is.EqualTo(2));
            Assert.That(unlimitedStorage.UsedVolume, Is.EqualTo(0));
            Assert.That(cappedStorage.TryAdd("CLU-101", 3, out var cappedCount), Is.True);
            Assert.That(cappedCount, Is.EqualTo(3));
            Assert.That(cappedStorage.UsedVolume, Is.EqualTo(0));
        }

        [Test]
        public void TryAdd_InvalidAmountOrEmptyId_Rejected()
        {
            var bag = new ItemContainerModel(_volumes, 80);

            Assert.That(bag.TryAdd("RES-101", 0, out _), Is.False);
            Assert.That(bag.TryAdd("RES-101", -3, out _), Is.False);
            Assert.That(bag.TryAdd("", 1, out _), Is.False);
            Assert.That(bag.TryAdd(null, 1, out _), Is.False);
            Assert.That(bag.Items, Is.Empty);
        }

        [Test]
        public void TryRemove_PartialAndFull_UpdatesCountVolumeAndRemovesEmptyStack()
        {
            var bag = new ItemContainerModel(_volumes, 80);
            bag.TryAdd("RES-101", 4, out _);
            bag.TryAdd("RES-103", 3, out _); // total volume: 4 + 6 = 10

            Assert.That(bag.TryRemove("RES-103", 1, out var afterPartial), Is.True);
            Assert.That(afterPartial, Is.EqualTo(2));
            Assert.That(bag.UsedVolume, Is.EqualTo(8));

            Assert.That(bag.TryRemove("RES-101", 4, out var afterFull), Is.True);
            Assert.That(afterFull, Is.EqualTo(0));
            Assert.That(bag.GetCount("RES-101"), Is.EqualTo(0));
            Assert.That(bag.Has("RES-101"), Is.False);
            Assert.That(bag.Items, Has.Count.EqualTo(1));
            Assert.That(bag.Items[0].ItemId, Is.EqualTo("RES-103"));
            Assert.That(bag.UsedVolume, Is.EqualTo(4));
        }

        [Test]
        public void TryRemove_MoreThanOwned_RejectedAndUnchanged()
        {
            var bag = new ItemContainerModel(_volumes, 80);
            bag.TryAdd("RES-101", 2, out _);

            Assert.That(bag.TryRemove("RES-101", 3, out var remaining), Is.False);
            Assert.That(remaining, Is.EqualTo(2));
            Assert.That(bag.GetCount("RES-101"), Is.EqualTo(2));
            Assert.That(bag.UsedVolume, Is.EqualTo(2));
        }

        [Test]
        public void Has_ChecksPositiveAmountsOnly()
        {
            var bag = new ItemContainerModel(_volumes, 80);
            bag.TryAdd("RES-101", 3, out _);

            Assert.That(bag.Has("RES-101", 1), Is.True);
            Assert.That(bag.Has("RES-101", 3), Is.True);
            Assert.That(bag.Has("RES-101", 4), Is.False);
            Assert.That(bag.Has("RES-101", 0), Is.False);
            Assert.That(bag.Has("RES-101", -1), Is.False);
        }

        [Test]
        public void ReplaceSnapshot_MergesDuplicatesAndRaisesChanged()
        {
            var bag = new ItemContainerModel(_volumes, 80);
            var changed = 0;
            bag.Changed += () => changed++;

            bag.ReplaceSnapshot(new[]
            {
                new ItemStack("RES-101", 2),
                new ItemStack("RES-101", 3),
                new ItemStack("RES-103", 1)
            }, 100);

            Assert.That(changed, Is.EqualTo(1));
            Assert.That(bag.Capacity, Is.EqualTo(100));
            Assert.That(bag.UsedVolume, Is.EqualTo(7));
            Assert.That(bag.GetCount("RES-101"), Is.EqualTo(5));
            Assert.That(bag.GetCount("RES-103"), Is.EqualTo(1));
        }

        [Test]
        public void ReplaceSnapshot_StacksExceedCapacity_LeavesBagUntouched()
        {
            var bag = new ItemContainerModel(_volumes, 100);
            bag.TryAdd("RES-101", 3, out _);
            var changes = 0;
            bag.Changed += () => changes++;

            var applied = bag.ReplaceSnapshot(new[]
            {
                new ItemStack("RES-103", 20),
                new ItemStack("RES-103", 21)
            }, 80);

            Assert.That(applied, Is.False);
            Assert.That(bag.Capacity, Is.EqualTo(100));
            Assert.That(bag.UsedVolume, Is.EqualTo(3));
            Assert.That(bag.GetCount("RES-101"), Is.EqualTo(3));
            Assert.That(bag.GetCount("RES-103"), Is.Zero);
            Assert.That(changes, Is.Zero);
        }

        [TestCase("CLU-101", false)]
        [TestCase("RES-999", false)]
        [TestCase("RES-999", true)]
        public void ReplaceSnapshot_InvalidCatalogEntry_LeavesContainerUntouched(string itemId, bool isStorage)
        {
            var capacity = isStorage ? 0 : 80;
            var container = new ItemContainerModel(_volumes, capacity, allowZeroVolume: isStorage);
            container.TryAdd("RES-101", 3, out _);

            Assert.That(container.ReplaceSnapshot(new[] { new ItemStack(itemId, 1) }, capacity), Is.False);
            Assert.That(container.GetCount("RES-101"), Is.EqualTo(3));
            Assert.That(container.GetCount(itemId), Is.Zero);
            Assert.That(container.UsedVolume, Is.EqualTo(3));
        }

        [Test]
        public void ReplaceSnapshot_StorageWithUnlimitedCapacity_AcceptsKnownItemsWithZeroVolume()
        {
            var storage = new ItemContainerModel(_volumes, 40, allowZeroVolume: true);

            Assert.That(storage.ReplaceSnapshot(new[]
            {
                new ItemStack("CLU-101", 1),
                new ItemStack("RES-103", 41)
            }, 0), Is.True);
            Assert.That(storage.Capacity, Is.Zero);
            Assert.That(storage.UsedVolume, Is.EqualTo(82));
            Assert.That(storage.GetCount("CLU-101"), Is.EqualTo(1));
        }

        private sealed class MutableVolumeProvider : IItemVolumeProvider
        {
            public int Volume { get; set; } = 2;

            public bool TryGetVolume(string itemId, out int volume)
            {
                if (itemId == "RES-103")
                {
                    volume = Volume;
                    return true;
                }
                volume = 0;
                return false;
            }
        }

        [Test]
        public void TryRemove_WhenItemVolumeChangesAtRuntime_RecomputesUsedVolumeWithoutDrift()
        {
            var dynamicVolumes = new MutableVolumeProvider { Volume = 2 };
            var bag = new ItemContainerModel(dynamicVolumes, 80);
            bag.TryAdd("RES-103", 2, out _); // UsedVolume = 4

            dynamicVolumes.Volume = 1; // Simulate editing InventoryConfig in Play mode
            Assert.That(bag.TryRemove("RES-103", 2, out var remaining), Is.True);

            Assert.That(remaining, Is.EqualTo(0));
            Assert.That(bag.Items, Is.Empty);
            Assert.That(bag.UsedVolume, Is.EqualTo(0));
        }
    }
}
