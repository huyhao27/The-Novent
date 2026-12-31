using System;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>
    /// Runs the day on the host: listens to trip/trade events from other modules and to player
    /// requests, applies DayCycleModel and announces each change. On clients it ignores those inputs;
    /// the host's values arrive through ApplySynced from the netcode adapter. The host saves the day
    /// with the world and autosaves at the GDD's three points: after a trip, after trading, on sleep.
    /// </summary>
    public sealed class DayCycleService : ISyncedDayCycle, IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly Func<INetSession> _session;
        private readonly SaveService _save;
        private readonly Func<IWorldLibrary> _worlds;
        private DayCycleModel _model = new();

        /// <param name="worlds">Null result = no world module installed; the day then runs unsaved.</param>
        public DayCycleService(IRequestChannel requests, Func<INetSession> session, SaveService save, Func<IWorldLibrary> worlds)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _worlds = worlds ?? throw new ArgumentNullException(nameof(worlds));
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
            _requests.Register<SleepRequest>(HandleSleep);
            _requests.Register<OpenTradeRequest>(HandleOpenTrade);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Subscribe(HandleTradeEnded);
        }

        public int Day => _model.Day;

        public DayPhase Phase => _model.Phase;

        public int TripsTaken => _model.TripsTaken;

        public bool IsTripActive => _model.IsTripActive;

        public bool CanStartTrip => _model.CanStartTrip;

        /// <summary>
        /// A live change from the host (a client receiving it, or a host-side cheat): replaces the
        /// state and announces it, with DayStartedEvent only when the day moved forward.
        /// </summary>
        public void ApplySynced(int day, DayPhase phase, int tripsTaken, bool isTripActive)
        {
            var isNewDay = day > _model.Day;
            Replace(day, phase, tripsTaken, isTripActive);
            Announce(isNewDay);
        }

        /// <summary>
        /// A snapshot, not an event: a world just loaded or a client just joined. Announces the phase
        /// but never DayStartedEvent, so modules that react to a new day do not run on load or join.
        /// </summary>
        public void Restore(int day, DayPhase phase, int tripsTaken, bool isTripActive)
        {
            Replace(day, phase, tripsTaken, isTripActive);
            Announce(false);
        }

        public void Dispose()
        {
            _requests.Unregister<SleepRequest>(HandleSleep);
            _requests.Unregister<OpenTradeRequest>(HandleOpenTrade);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Unsubscribe(HandleWorldSaving);
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            var data = _save.TryGet(DayCycleSaveData.Key, out DayCycleSaveData saved) ? saved : new DayCycleSaveData();
            Restore(data.day, (DayPhase)data.phase, data.tripsTaken, false);
        }

        private void HandleWorldSaving(WorldSavingEvent e)
        {
            // GDD: quitting mid-trip resumes at the last save point, before that trip. A save taken
            // while a trip is out therefore records the moment the airlock opened, not the trip itself.
            var trips = _model.IsTripActive ? _model.TripsTaken - 1 : _model.TripsTaken;
            var phase = _model.IsTripActive ? (trips == 0 ? DayPhase.Preparation : DayPhase.Trip1) : _model.Phase;
            _save.Set(DayCycleSaveData.Key, new DayCycleSaveData
            {
                day = _model.Day,
                phase = (int)phase,
                tripsTaken = trips
            });
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            Apply(_model.TryStartTrip, "start a trip");
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            if (Apply(_model.TryEndTrip, "end a trip"))
            {
                Autosave();
            }
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            if (Apply(_model.TryEndTrade, "end trading"))
            {
                Autosave();
            }
        }

        private void HandleOpenTrade(PlayerId sender, OpenTradeRequest request)
        {
            Apply(_model.TryOpenTrade, $"open trading for {sender}");
        }

        private void HandleSleep(PlayerId sender, SleepRequest request)
        {
            if (Apply(_model.TrySleep, $"sleep for {sender}"))
            {
                Autosave();
            }
        }

        // The host check comes before the step: on a client the model only changes through ApplySynced.
        private bool Apply(Func<bool> step, string what)
        {
            if (!_session().IsHost)
            {
                return false;
            }
            var day = _model.Day;
            if (!step())
            {
                Debug.LogWarning($"Day {_model.Day} {_model.Phase}: cannot {what} now.");
                return false;
            }
            Announce(day != _model.Day);
            return true;
        }

        private void Autosave()
        {
            var worlds = _worlds();
            if (worlds?.Current != null)
            {
                worlds.SaveCurrent();
            }
        }

        private void Announce(bool dayChanged)
        {
            if (dayChanged)
            {
                EventBus<DayStartedEvent>.Publish(new DayStartedEvent(_model.Day));
            }
            EventBus<DayPhaseChangedEvent>.Publish(new DayPhaseChangedEvent(_model.Day, _model.Phase, _model.IsTripActive));
        }

        private void Replace(int day, DayPhase phase, int tripsTaken, bool isTripActive)
        {
            _model = new DayCycleModel(day, phase, tripsTaken);
            if (isTripActive)
            {
                _model = RestoreActiveTrip(_model);
            }
        }

        // Rebuilds "trip N is out" by replaying the start, so phase and trip count stay consistent.
        private static DayCycleModel RestoreActiveTrip(DayCycleModel model)
        {
            var restored = new DayCycleModel(model.Day, DayPhase.Preparation, Math.Max(1, model.TripsTaken) - 1);
            restored.TryStartTrip();
            return restored;
        }
    }
}
