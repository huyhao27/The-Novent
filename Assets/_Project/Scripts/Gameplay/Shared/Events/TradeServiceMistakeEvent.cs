using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The charge was let go outside the zone, or a sound module was picked. The ship waits a moment before the next try.</summary>
    public readonly struct TradeServiceMistakeEvent
    {
        public TradeServiceMistakeEvent(int dock, ServiceKind kind)
        {
            Dock = dock;
            Kind = kind;
        }

        public int Dock { get; }

        public ServiceKind Kind { get; }
    }
}
