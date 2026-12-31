using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Storage;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Storage
{
    public class StorageServiceTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void TryTake_OneItemShort_TakesNothing()
        {
            _rig.Give(new ItemAmount("RES-101", 5), new ItemAmount("RES-102", 1));

            var isTaken = _rig.Storage.TryTake(new[] { new ItemAmount("RES-101", 2), new ItemAmount("RES-102", 2) });

            Assert.That(isTaken, Is.False);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(5));
        }

        [Test]
        public void TryTake_SameItemTwice_NeedsTheSum()
        {
            _rig.Give(new ItemAmount("RES-101", 3));

            Assert.That(_rig.Storage.TryTake(new[] { new ItemAmount("RES-101", 2), new ItemAmount("RES-101", 2) }), Is.False);
            Assert.That(_rig.Storage.TryTake(new[] { new ItemAmount("RES-101", 2), new ItemAmount("RES-101", 1) }), Is.True);
            Assert.That(_rig.Storage.Items, Is.Empty);
        }

        [Test]
        public void TryTake_ItemsAndTally_PublishesOnlyAfterBothAreTaken()
        {
            _rig.Give(new ItemAmount("COM-101", 2));
            _rig.Storage.AddTally(150);
            var changes = new List<(int items, int tally)>();
            EventBus<StorageChangedEvent>.Subscribe(_ => changes.Add((_rig.Storage.Count("COM-101"), _rig.Storage.Tally)));
            var cost = new[] { new ItemAmount("COM-101", 2) };

            Assert.That(_rig.Storage.TryTake(cost, 151), Is.False);
            Assert.That(_rig.Storage.TryTake(new[] { new ItemAmount("COM-101", 3) }, 150), Is.False);
            Assert.That(changes, Is.Empty);
            Assert.That(_rig.Storage.Count("COM-101"), Is.EqualTo(2));
            Assert.That(_rig.Storage.Tally, Is.EqualTo(150));

            Assert.That(_rig.Storage.TryTake(cost, 150), Is.True);
            Assert.That(changes, Is.EqualTo(new[] { (0, 0) }));
        }

        [Test]
        public void Add_SameBlueprintTwice_KeepsOne()
        {
            _rig.Give(new ItemAmount("BPR-111", 1), new ItemAmount("BPR-111", 1));

            Assert.That(_rig.Storage.Count("BPR-111"), Is.EqualTo(1));
        }

        [Test]
        public void TrySpendTally_NotEnough_LeavesTally()
        {
            _rig.Storage.AddTally(10);

            Assert.That(_rig.Storage.TrySpendTally(11), Is.False);
            Assert.That(_rig.Storage.TrySpendTally(-1), Is.False);
            Assert.That(_rig.Storage.Tally, Is.EqualTo(10));
        }

        [Test]
        public void Reload_KeepsItemsSpecimensAndTally()
        {
            _rig.Give(new ItemAmount("RES-101", 3));
            _rig.Storage.AddTally(70);
            _rig.Storage.AddSpecimen(new Specimen { Id = "1-a", SpeciesId = "DL-G01", WeightGrams = 900, IsLive = true, Stars = 2 });

            _rig = _rig.Reload();

            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(3));
            Assert.That(_rig.Storage.Tally, Is.EqualTo(70));
            Assert.That(_rig.Storage.TryTakeSpecimen("1-a", out var specimen), Is.True);
            Assert.That(specimen.Stars, Is.EqualTo(2));
            Assert.That(_rig.Storage.Specimens, Is.Empty);
        }

        [Test]
        public void DevCheat_AddItemAndTally_AreAdded()
        {
            _rig.Cheat(DevCheat.AddItem, "RES-103", 4);
            _rig.Cheat(DevCheat.AddTally, null, 25);

            Assert.That(_rig.Storage.Count("RES-103"), Is.EqualTo(4));
            Assert.That(_rig.Storage.Tally, Is.EqualTo(25));
        }
    }
}
