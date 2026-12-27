using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The crew accepted the service a docked ship asked for.</summary>
    public readonly struct TradeServiceStartedEvent
    {
        public TradeServiceStartedEvent(int dock, ServiceKind kind)
        {
            Dock = dock;
            Kind = kind;
        }

        public int Dock { get; }

        public ServiceKind Kind { get; }
    }
}
