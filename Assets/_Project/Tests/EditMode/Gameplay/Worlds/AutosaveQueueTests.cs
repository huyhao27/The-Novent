using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using Novent.Gameplay.Worlds;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Worlds
{
    public class AutosaveQueueTests
    {
        private sealed class CountingLibrary : IWorldLibrary
        {
            public int Saves { get; private set; }
            public WorldInfo Current { get; set; } = new();

            public bool SaveCurrent()
            {
                Saves++;
                return true;
            }

            public IReadOnlyList<WorldInfo> List() => throw new NotSupportedException();
            public bool TryCreate(string name, int? seed, out WorldInfo world) => throw new NotSupportedException();
            public bool TryOpen(string name, out WorldInfo world) => throw new NotSupportedException();
            public bool Delete(string name) => throw new NotSupportedException();
            public bool IsFromNewerGame(string name) => throw new NotSupportedException();
        }

        private CountingLibrary _worlds;
        private CrewSession _session;
        private AutosaveQueue _queue;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _worlds = new CountingLibrary();
            _session = new CrewSession();
            _queue = new AutosaveQueue(_worlds, () => _session);
        }

        [TearDown]
        public void TearDown()
        {
            _queue.Dispose();
            EventBusRegistry.ClearAll();
        }

        private static void Checkpoint() => EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());

        [Test]
        public void Flush_SeveralCheckpoints_SavesOnce()
        {
            _queue.Flush();
            Checkpoint();
            Checkpoint();
            Assert.That(_worlds.Saves, Is.Zero);

            _queue.Flush();
            _queue.Flush();

            Assert.That(_worlds.Saves, Is.EqualTo(1));
        }

        [Test]
        public void Flush_GuestOrNoWorld_DoesNotSave()
        {
            _session.IsHost = false;
            Checkpoint();
            _queue.Flush();

            _session.IsHost = true;
            _worlds.Current = null;
            Checkpoint();
            _queue.Flush();

            Assert.That(_worlds.Saves, Is.Zero);
        }
    }
}
