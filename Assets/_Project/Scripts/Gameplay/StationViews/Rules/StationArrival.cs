using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Remembers across scene loads how the crew last came home, so the station scene knows where to
    /// put the walker. Per machine, not saved: a reopened world starts at the bed.
    /// </summary>
    public sealed class StationArrival : IDisposable
    {
        public StationArrival()
        {
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
        }

        public StationSpawn Next { get; private set; } = StationSpawn.Bed;

        /// <summary>People who have walked in once in this world; from then on they are simply there.</summary>
        public HashSet<string> SettledResidents { get; } = new();

        public void Dispose()
        {
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            SettledResidents.Clear();
            Next = StationSpawn.Bed;
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            Next = StationSpawn.Bed;
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            Next = StationSpawn.Airlock;
        }

        // Set when the session opens: its end may already be loading the station while others still listen.
        private void HandleTradeStarted(TradeStartedEvent e)
        {
            Next = StationSpawn.Port;
        }
    }
}
