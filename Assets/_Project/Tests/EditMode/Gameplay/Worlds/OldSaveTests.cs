using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Equipment;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Station;
using Novent.Gameplay.Storage;
using Novent.Gameplay.Story;
using Novent.Gameplay.Trade;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Worlds
{
    /// <summary>Files of earlier builds still open, and a newer one is left alone.</summary>
    public class OldSaveTests
    {
        private const string Slot = "world-ember";

        [Serializable]
        private sealed class File
        {
            public int version;
            public List<Entry> entries = new();
        }

        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string json;
        }

        private MemorySaveStore _store;

        [SetUp]
        public void SetUp() => _store = new MemorySaveStore();

        [TearDown]
        public void TearDown() => EventBusRegistry.ClearAll();

        // The sections as the classes of commit 35bb025 wrote them (save version 1): no tank levels, no map of the day.
        private static string Version(int version)
        {
            var file = new File { version = version };
            void Add(string key, string json) => file.entries.Add(new Entry { key = key, json = json });
            Add("world.meta", "{\"Name\":\"Ember\",\"Slot\":\"world-ember\",\"Seed\":7,\"LastSavedUtcTicks\":1}");
            Add("day-cycle", "{\"Day\":4,\"Phase\":2}");
            Add("storage", "{\"Tally\":120,\"Items\":[{\"ItemId\":\"RES-101\",\"Quantity\":3}," +
                "{\"ItemId\":\"CGO-102\",\"Quantity\":2}],\"Specimens\":[{\"Id\":\"s1\",\"SpeciesId\":\"DL-G01\"," +
                "\"WeightGrams\":1200,\"IsLive\":true,\"Stars\":2}]}");
            Add("station", "{\"RepairedRooms\":[\"KH05\"]}");
            Add("story", "{\"Milestones\":[\"C1.1\"],\"Flags\":[],\"Scenes\":[]}");
            Add("equipment", "{\"Levels\":[{\"TargetId\":\"TOL-601\",\"Level\":2}],\"Loadout\":[\"TOL-601\"],\"Bottles\":1}");
            Add("expedition", "{\"TripIndex\":5,\"IsTripRunning\":false,\"LastResult\":{\"Outcome\":1,\"TripIndex\":5}}");
            Add("trade", "{\"reputation\":12,\"highestRank\":2,\"sessionsPlayed\":3,\"isSessionOpen\":false}");
            return JsonUtility.ToJson(file);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Load_EarlierVersion_KeepsEverySection(int version)
        {
            _store.Write(Slot, Version(version));
            var save = new SaveService(_store);

            Assert.That(save.Load(Slot), Is.True);

            Assert.That(save.TryGet(DayCycleSaveData.Key, out DayCycleSaveData day) ? day.Day : 0, Is.EqualTo(4));
            Assert.That(save.TryGet(StorageSaveData.Key, out StorageSaveData storage) ? storage.Tally : 0, Is.EqualTo(120));
            Assert.That(storage.Specimens, Has.Count.EqualTo(1));
            Assert.That(save.TryGet(StationSaveData.Key, out StationSaveData station) ? station.RepairedRooms : null,
                Is.EqualTo(new[] { "KH05" }));
            Assert.That(save.TryGet(StorySaveData.Key, out StorySaveData story) ? story.Milestones : null,
                Is.EqualTo(new[] { "C1.1" }));
            Assert.That(save.TryGet(EquipmentSaveData.Key, out EquipmentSaveData tools) ? tools.Bottles : 0, Is.EqualTo(1));
            Assert.That(save.TryGet(ExpeditionSaveData.Key, out ExpeditionSaveData trips) ? trips.TripIndex : 0, Is.EqualTo(5));
            Assert.That(save.TryGet(TradeSaveData.Key, out TradeSaveData trade) ? trade.reputation : 0, Is.EqualTo(12));
        }

        [Test]
        public void Restore_LegacyToolLevelBelongsToHost()
        {
            _store.Write(Slot, Version(3));
            var save = new SaveService(_store);
            Assert.That(save.Load(Slot), Is.True);
            Assert.That(save.TryGet(EquipmentSaveData.Key, out EquipmentSaveData data), Is.True);
            using var rig = new ChapterRig();
            rig.Equipment.Restore(data);
            var guest = rig.Session.Join(2);

            Assert.That(rig.Equipment.LevelOf(PlayerId.Local, GameIds.PlasmaTether), Is.EqualTo(2));
            Assert.That(rig.Equipment.LevelOf(guest, GameIds.PlasmaTether), Is.EqualTo(1));
        }

        [TestCase("CGO-102", "RES-102", 4)]
        [TestCase("CGO-103", "RES-103", 2)]
        [TestCase("CGO-104", "RES-105", 2)]
        [TestCase("CGO-109", "RES-106", 1)]
        [TestCase("CGO-113", "COM-105", 1)]
        public void Restore_RemovedGoods_TurnIntoMaterials(string old, string item, int each)
        {
            using var rig = new ChapterRig();

            rig.Storage.Restore(new StorageSaveData { Items = { new ItemAmount(item, 1), new ItemAmount(old, 3) } });

            Assert.That(rig.Storage.Count(old), Is.Zero);
            Assert.That(rig.Storage.Count(item), Is.EqualTo(1 + 3 * each));
        }

        [TestCase("CGO-151:2", "DL-G01", 1300, 2)]
        [TestCase("CGO-152:3", "DL-G02", 1800, 3)]
        [TestCase("CGO-153:1", "DL-G04", 1000, 1)]
        [TestCase("CGO-154:0", "DL-G05", 7500, 0)]
        public void Restore_RemovedAnimalGoods_ComeBackAsAnimals(string old, string species, int grams, int stars)
        {
            using var rig = new ChapterRig();

            rig.Storage.Restore(new StorageSaveData { Items = { new ItemAmount(old, 2) } });

            Assert.That(rig.Storage.Items, Is.Empty);
            Assert.That(rig.Storage.Specimens, Has.Count.EqualTo(2));
            Assert.That(rig.Storage.Specimens[0].Id, Is.Not.EqualTo(rig.Storage.Specimens[1].Id));
            var animal = rig.Storage.Specimens[1];
            Assert.That((animal.SpeciesId, animal.WeightGrams, animal.IsLive, animal.Stars),
                Is.EqualTo((species, grams, stars > 0, stars)));
        }

        [Test]
        public void Restore_IdNotInTheTable_IsKept()
        {
            using var rig = new ChapterRig();

            rig.Storage.Restore(new StorageSaveData
            {
                Items = { new ItemAmount("CGO-101", 2), new ItemAmount("CGO-999:1", 4) }
            });

            Assert.That(rig.Storage.Count("CGO-101"), Is.EqualTo(2));
            Assert.That(rig.Storage.Count("CGO-999:1"), Is.EqualTo(4));
        }

        [Test]
        public void Save_OverANewerFile_LeavesIt()
        {
            var newer = Version(SaveService.CurrentVersion + 1);
            _store.Write(Slot, newer);
            var save = new SaveService(_store);

            Assert.That(save.IsFromNewerGame(Slot), Is.True);
            Assert.Throws<InvalidOperationException>(() => save.Load(Slot));
            save.OpenEmpty(Slot);
            save.Save();

            Assert.That(_store.TryRead(Slot, out var onDisk) ? onDisk : null, Is.EqualTo(newer));
        }

        [Test]
        public void Load_EmptyFileWithABackup_ReadsTheBackup()
        {
            _store.Write(Slot, Version(2));
            _store.Write(Slot, "");
            var save = new SaveService(_store);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("damaged"));

            Assert.That(save.Load(Slot), Is.True);
            Assert.That(save.Has(StorageSaveData.Key), Is.True);
        }
    }
}
