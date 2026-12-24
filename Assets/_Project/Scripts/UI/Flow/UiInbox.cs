using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;

namespace Novent.UI.Flow
{
    /// <summary>
    /// Reports the player has not read yet. Lives for the whole run, because a trip ends in one Unity
    /// scene and its report is read in the next.
    /// </summary>
    public sealed class UiInbox : IDisposable
    {
        public UiInbox()
        {
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Subscribe(HandleTradeEnded);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
        }

        public bool HasTripReport { get; private set; }

        public bool HasTradeReport { get; private set; }

        /// <summary>Day to announce; 0 = nothing.</summary>
        public int NewDay { get; private set; }

        public void MarkTripRead()
        {
            HasTripReport = false;
        }

        public void MarkTradeRead()
        {
            HasTradeReport = false;
        }

        public void MarkDayShown()
        {
            NewDay = 0;
        }

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            HasTripReport = false;
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            HasTripReport = true;
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            HasTradeReport = true;
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            NewDay = e.Day;
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            HasTripReport = false;
            HasTradeReport = false;
            NewDay = 0;
        }
    }
}
