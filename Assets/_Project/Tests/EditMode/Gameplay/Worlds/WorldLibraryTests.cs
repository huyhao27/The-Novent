using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Worlds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Gameplay.Worlds
{
    public class WorldLibraryTests
    {
        [Serializable]
        private sealed class StorageSection
        {
            public int crates;
        }

        private sealed class TestSession : INetSession
        {
            public bool IsHost { get; set; } = true;
            public PlayerId LocalPlayer => PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => new[] { PlayerId.Local };
            public int WorldSeed => 0;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }
        }

        private MemorySaveStore _store;
        private TestSession _session;

        [SetUp]
        public void SetUp()
        {
            _store = new MemorySaveStore();
            _session = new TestSession();
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAll();
        }

        // A fresh library over the same store stands for "quit the game and start it again".
        private WorldLibrary NewLibrary()
        {
            return new WorldLibrary(_store, new SaveService(_store), () => _session);
        }

        [Test]
        public void TryCreate_ListsWorldWithSeed()
        {
            var library = NewLibrary();

            Assert.That(library.TryCreate("Ember", 99, out var world), Is.True);

            Assert.That(world.Seed, Is.EqualTo(99));
            Assert.That(library.Current, Is.SameAs(world));
            Assert.That(NewLibrary().List(), Has.Count.EqualTo(1));
        }

        [Test]
        public void SaveThenReopen_KeepsSeedAndEachModuleSection()
        {
            var save = new SaveService(_store);
            var library = new WorldLibrary(_store, save, () => _session);
            var crates = 0;
            void HandleSaving(WorldSavingEvent _) => save.Set("storage", new StorageSection { crates = crates });
            EventBus<WorldSavingEvent>.Subscribe(HandleSaving);
            library.TryCreate("Ember", 1234, out _);
            crates = 7;
            library.SaveCurrent();
            EventBus<WorldSavingEvent>.Unsubscribe(HandleSaving);

            var reopenedSave = new SaveService(_store);
            var reopened = new WorldLibrary(_store, reopenedSave, () => _session);
            StorageSection restored = null;
            EventBus<WorldOpenedEvent>.Subscribe(_ => reopenedSave.TryGet("storage", out restored));

            Assert.That(reopened.TryOpen("Ember", out var world), Is.True);
            Assert.That(world.Seed, Is.EqualTo(1234));
            Assert.That(restored?.crates, Is.EqualTo(7));
        }

        [Test]
        public void TwoWorlds_AreIndependent()
        {
            var save = new SaveService(_store);
            var library = new WorldLibrary(_store, save, () => _session);
            library.TryCreate("A", 1, out _);
            save.Set("storage", new StorageSection { crates = 1 });
            library.SaveCurrent();
            library.TryCreate("B", 2, out _);

            Assert.That(save.Has("storage"), Is.False);

            library.TryOpen("A", out var a);
            Assert.That(a.Seed, Is.EqualTo(1));
            Assert.That(save.Has("storage"), Is.True);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void TryCreate_EmptyName_Fails(string name)
        {
            Assert.That(NewLibrary().TryCreate(name, 1, out _), Is.False);
        }

        [Test]
        public void TryCreate_DuplicateName_Fails()
        {
            var library = NewLibrary();
            library.TryCreate("Ember", 1, out _);

            Assert.That(library.TryCreate("Ember", 2, out _), Is.False);
        }

        [Test]
        public void TryCreate_NamesWithSameSlug_GetDifferentSlots()
        {
            var library = NewLibrary();
            library.TryCreate("Trạm 1", 1, out var first);
            library.TryCreate("Trạm-1", 2, out var second);

            Assert.That(second.Slot, Is.Not.EqualTo(first.Slot));
        }

        [Test]
        public void Client_CannotCreateOrSave_AndWritesNoFile()
        {
            var library = NewLibrary();
            _session.IsHost = false;
            LogAssert.Expect(LogType.Warning, new Regex("only the host"));

            Assert.That(library.TryCreate("Ember", 1, out _), Is.False);
            Assert.That(_store.TryRead(WorldLibrary.IndexSlot, out _), Is.False);
        }

        [Test]
        public void Client_SaveCurrent_IsRefused()
        {
            var library = NewLibrary();
            library.TryCreate("Ember", 1, out _);
            _session.IsHost = false;
            LogAssert.Expect(LogType.Warning, new Regex("only the host"));

            Assert.That(library.SaveCurrent(), Is.False);
        }

        [Test]
        public void TryOpen_SlotWithoutData_ClosesCurrentSoSaveCannotHitWrongSlot()
        {
            var library = NewLibrary();
            library.TryCreate("Broken", 1, out var broken);
            library.TryCreate("Ember", 2, out _);
            _store.Delete(broken.Slot);
            LogAssert.Expect(LogType.Warning, new Regex("no data"));

            Assert.That(library.TryOpen("Broken", out _), Is.False);
            Assert.That(library.Current, Is.Null);
            Assert.That(library.SaveCurrent(), Is.False);
        }

        [Test]
        public void TryCreate_LeftoverFileForSlot_GetsFreshSlot()
        {
            _store.Write("world-ember", "{\"version\":1,\"entries\":[]}");

            NewLibrary().TryCreate("Ember", 1, out var world);

            Assert.That(world.Slot, Is.Not.EqualTo("world-ember"));
        }

        [Test]
        public void TryOpen_Unknown_Fails()
        {
            Assert.That(NewLibrary().TryOpen("Nowhere", out _), Is.False);
        }

        [Test]
        public void Delete_RemovesFromListAndStore()
        {
            var library = NewLibrary();
            library.TryCreate("Ember", 1, out var world);

            Assert.That(library.Delete("Ember"), Is.True);
            Assert.That(library.List(), Is.Empty);
            Assert.That(_store.TryRead(world.Slot, out _), Is.False);
            Assert.That(library.Current, Is.Null);
        }
    }
}
