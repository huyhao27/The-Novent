using System;
using System.IO;
using System.Text.RegularExpressions;
using Novent.Core.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Core
{
    public class SaveBackupTests
    {
        [Serializable]
        private sealed class StationSection
        {
            public int tally;
        }

        [Serializable]
        private sealed class VolumeSection
        {
            public float music;
        }

        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "novent-backup-tests-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static void SaveTally(SaveService save, int tally)
        {
            save.Set("station", new StationSection { tally = tally });
            save.Save();
        }

        [Test]
        public void DamagedMainFile_LoadsPreviousSave()
        {
            var store = new FileSaveStore(_folder);
            var save = new SaveService(store);
            save.Load("world-1");
            SaveTally(save, 10);
            SaveTally(save, 20);
            File.WriteAllText(Path.Combine(_folder, "world-1.json"), "{ not json");
            LogAssert.Expect(LogType.Warning, new Regex("previous save"));

            var reopened = new SaveService(store);

            Assert.That(reopened.Load("world-1"), Is.True);
            Assert.That(reopened.TryGet("station", out StationSection station), Is.True);
            Assert.That(station.tally, Is.EqualTo(10));
        }

        [Test]
        public void MainAndBackupDamaged_ThrowsAndKeepsFiles()
        {
            var store = new MemorySaveStore();
            store.Write("world-1", "{ bad");
            store.Write("world-1", "{ also bad");

            Assert.Throws<InvalidOperationException>(() => new SaveService(store).Load("world-1"));
            Assert.That(store.TryRead("world-1", out _), Is.True);
        }

        [Test]
        public void Write_KeepsPreviousVersionAsBackup()
        {
            var store = new FileSaveStore(_folder);
            store.Write("slot", "first");
            store.Write("slot", "second");

            Assert.That(store.TryReadBackup("slot", out var backup), Is.True);
            Assert.That(backup, Is.EqualTo("first"));
        }

        [Test]
        public void Delete_RemovesBackupToo()
        {
            var store = new FileSaveStore(_folder);
            store.Write("slot", "first");
            store.Write("slot", "second");

            store.Delete("slot");

            Assert.That(store.TryReadBackup("slot", out _), Is.False);
        }

        [Test]
        public void LocalSaves_ProfileAndSettings_IgnoreWorldSwitches()
        {
            var store = new MemorySaveStore();
            var local = new LocalSaves(store);
            local.Settings.Set("audio", new VolumeSection { music = 0.4f });
            local.Settings.Save();

            var world = new SaveService(store);
            world.Load("world-a");
            world.Load("world-b");

            var reloaded = new LocalSaves(store);
            Assert.That(reloaded.Settings.TryGet("audio", out VolumeSection audio), Is.True);
            Assert.That(audio.music, Is.EqualTo(0.4f));
            Assert.That(reloaded.Profile.Slot, Is.EqualTo(LocalSaves.ProfileSlot));
        }

        [Test]
        public void LocalSaves_UnreadableSettings_StartsWithDefaults()
        {
            var store = new MemorySaveStore();
            store.Write(LocalSaves.SettingsSlot, "{ bad");
            LogAssert.Expect(LogType.Warning, new Regex("default settings"));

            var local = new LocalSaves(store);

            Assert.That(local.Settings.Has("audio"), Is.False);
            Assert.That(local.Settings.Slot, Is.EqualTo(LocalSaves.SettingsSlot));
        }
    }
}
