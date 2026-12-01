using System;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>
    /// Runs the day on the host: listens to trip/trade events from other modules and to player
    /// requests, applies DayCycleModel and announces each change. On clients it ignores those inputs;
    /// the synced state reaches it through ApplySynced (task 2A-02).
    /// </summary>
    public sealed class DayCycleService : IDayCycle, IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly Func<INetSession> _session;
        private DayCycleModel _model = new();

        public DayCycleService(IRequestChannel requests, Func<INetSession> session)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _session = session ?? throw new ArgumentNullException(nameof(session));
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

        /// <summary>Replaces the whole state (world loaded, or a client receiving the host's values) and announces it.</summary>
        public void ApplySynced(int day, DayPhase phase, int tripsTaken, bool isTripActive)
        {
            var dayChanged = day != _model.Day;
            _model = new DayCycleModel(day, phase, tripsTaken);
            if (isTripActive)
            {
                // A trip in progress is only ever restored on clients mid-session, never from a save.
                _model = RestoreActiveTrip(_model);
            }
            Announce(dayChanged);
        }

        public void Dispose()
        {
            _requests.Unregister<SleepRequest>(HandleSleep);
            _requests.Unregister<OpenTradeRequest>(HandleOpenTrade);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            Apply(_model.TryStartTrip, "start a trip");
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            Apply(_model.TryEndTrip, "end a trip");
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            Apply(_model.TryEndTrade, "end trading");
        }

        private void HandleOpenTrade(PlayerId sender, OpenTradeRequest request)
        {
            Apply(_model.TryOpenTrade, $"open trading for {sender}");
        }

        private void HandleSleep(PlayerId sender, SleepRequest request)
        {
            Apply(_model.TrySleep, $"sleep for {sender}");
        }

        // The host check comes before the step: on a client the model only changes through ApplySynced.
        private void Apply(Func<bool> step, string what)
        {
            if (!_session().IsHost)
            {
                return;
            }
            var day = _model.Day;
            if (!step())
            {
                Debug.LogWarning($"Day {_model.Day} {_model.Phase}: cannot {what} now.");
                return;
            }
            Announce(day != _model.Day);
        }

        private void Announce(bool dayChanged)
        {
            if (dayChanged)
            {
                EventBus<DayStartedEvent>.Publish(new DayStartedEvent(_model.Day));
            }
            EventBus<DayPhaseChangedEvent>.Publish(new DayPhaseChangedEvent(_model.Day, _model.Phase, _model.IsTripActive));
        }

        private static DayCycleModel RestoreActiveTrip(DayCycleModel model)
        {
            var restored = new DayCycleModel(model.Day, DayPhase.Preparation, model.TripsTaken - 1);
            restored.TryStartTrip();
            return restored;
        }
    }
}
