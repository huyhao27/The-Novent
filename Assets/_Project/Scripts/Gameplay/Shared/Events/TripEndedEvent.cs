using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The crew is home and the loot is settled, or waiting for a choice. Published on every machine.</summary>
    public readonly struct TripEndedEvent
    {
        public TripEndedEvent(TripResult result)
        {
            Result = result;
        }

        public TripResult Result { get; }
    }
}
