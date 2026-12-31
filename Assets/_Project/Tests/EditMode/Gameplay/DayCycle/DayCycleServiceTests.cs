using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Worlds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Gameplay.DayCycle
{
    public class DayCycleServiceTests
    {
        private sealed class TestSession : INetSession
        {
            public bool IsHost { get; set; } = true;
            public PlayerId LocalPlayer => PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => new[] { PlayerId.Local };
            public int WorldSeed => 0;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }
        }

        private readonly List<DayPhaseChangedEvent> _phases = new();
        private readonly List<int> _daysStarted = new();
        private RequestChannel _requests;
        private TestSession _session;
        private DayCycleService _service;
        private MemorySaveStore _store;
        private SaveService _save;
        private WorldLibrary _worlds;

        [SetUp]
        public void SetUp()
        {
            _phases.Clear();
            _daysStarted.Clear();
            _requests = new RequestChannel(() => PlayerId.Local);
            _session = new TestSession();
            _store = new MemorySaveStore();
            _save = new SaveService(_store);
            _worlds = new WorldLibrary(_store, _save, () => _session);
            _service = new DayCycleService(_requests, () => _session, _save, () => _worlds);
            EventBus<DayPhaseChangedEvent>.Subscribe(_phases.Add);
            EventBus<DayStartedEvent>.Subscribe(e => _daysStarted.Add(e.Day));
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void TripStartedEvent_OnHost_MovesToTrip1AndPublishes()
        {
            EventBus<TripStartedEvent>.Publish(default);

            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Trip1));
            Assert.That(_phases[^1].IsTripActive, Is.True);
        }

        [Test]
        public void SleepRequest_AtEndOfDay_PublishesNewDay()
        {
            _requests.Send(new OpenTradeRequest());
            EventBus<TradeEndedEvent>.Publish(default);

            _requests.Send(new SleepRequest());

            Assert.That(_service.Day, Is.EqualTo(2));
            Assert.That(_daysStarted, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void SleepRequest_TooEarly_WarnsAndChangesNothing()
        {
            LogAssert.Expect(LogType.Warning, new Regex("cannot sleep"));

            _requests.Send(new SleepRequest());

            Assert.That(_service.Day, Is.EqualTo(1));
            Assert.That(_phases, Is.Empty);
        }

        [Test]
        public void OnClient_EventsDoNotChangeTheDay()
        {
            _session.IsHost = false;

            EventBus<TripStartedEvent>.Publish(default);

            Assert.That(_phases, Is.Empty);
        }

        [Test]
        public void Restore_DoesNotAnnounceNewDay()
        {
            _service.Restore(5, DayPhase.Trade, 2, false);

            Assert.That(_service.Day, Is.EqualTo(5));
            Assert.That(_daysStarted, Is.Empty);
            Assert.That(_phases, Has.Count.EqualTo(1));
        }

        [Test]
        public void ApplySynced_ActiveTripWithZeroTrips_StaysConsistent()
        {
            _service.ApplySynced(1, DayPhase.Trip1, 0, true);

            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Trip1));
            Assert.That(_service.TripsTaken, Is.EqualTo(1));
        }

        [Test]
        public void SleepThenReopenWorld_RestoresTheDay()
        {
            _worlds.TryCreate("Ember", 1, out _);
            _requests.Send(new OpenTradeRequest());
            EventBus<TradeEndedEvent>.Publish(default);
            _requests.Send(new SleepRequest());
            _service.Dispose();

            var save = new SaveService(_store);
            var worlds = new WorldLibrary(_store, save, () => _session);
            _service = new DayCycleService(_requests, () => _session, save, () => worlds);
            worlds.TryOpen("Ember", out _);

            Assert.That(_service.Day, Is.EqualTo(2));
            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Preparation));
        }

        [Test]
        public void TripEnded_AutosavesTheWorld()
        {
            _worlds.TryCreate("Ember", 1, out _);
            EventBus<TripStartedEvent>.Publish(default);

            EventBus<TripEndedEvent>.Publish(default);

            var save = new SaveService(_store);
            new WorldLibrary(_store, save, () => _session).TryOpen("Ember", out _);
            Assert.That(save.TryGet(DayCycleSaveData.Key, out DayCycleSaveData saved), Is.True);
            Assert.That(saved.tripsTaken, Is.EqualTo(1));
        }

        [Test]
        public void SaveDuringTrip_ReopensBeforeThatTrip()
        {
            _worlds.TryCreate("Ember", 1, out _);
            EventBus<TripStartedEvent>.Publish(default);
            _worlds.SaveCurrent();
            _service.Dispose();

            var save = new SaveService(_store);
            var worlds = new WorldLibrary(_store, save, () => _session);
            _service = new DayCycleService(_requests, () => _session, save, () => worlds);
            worlds.TryOpen("Ember", out _);

            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Preparation));
            Assert.That(_service.CanStartTrip, Is.True);
        }

        [Test]
        public void OpeningSavedWorld_DoesNotAnnounceNewDay()
        {
            _worlds.TryCreate("Ember", 1, out _);
            _service.ApplySynced(4, DayPhase.Preparation, 0, false);
            _worlds.SaveCurrent();
            _daysStarted.Clear();

            _worlds.TryOpen("Ember", out _);

            Assert.That(_service.Day, Is.EqualTo(4));
            Assert.That(_daysStarted, Is.Empty);
        }

        [Test]
        public void NewWorld_StartsAtDayOne()
        {
            _service.ApplySynced(4, DayPhase.Trade, 2, false);

            _worlds.TryCreate("Fresh", 1, out _);

            Assert.That(_service.Day, Is.EqualTo(1));
            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Preparation));
        }

        [Test]
        public void ApplySynced_ReplacesStateAndAnnouncesNewDay()
        {
            _service.ApplySynced(5, DayPhase.Trip2, 2, true);

            Assert.That(_service.Day, Is.EqualTo(5));
            Assert.That(_service.Phase, Is.EqualTo(DayPhase.Trip2));
            Assert.That(_service.IsTripActive, Is.True);
            Assert.That(_daysStarted, Is.EqualTo(new[] { 5 }));
        }
    }
}
