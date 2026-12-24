using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Every participant is ready. Published on every machine.</summary>
    public readonly struct TripStartedEvent
    {
        public TripStartedEvent(TripContext trip)
        {
            Trip = trip;
        }

        public TripContext Trip { get; }
    }
}
