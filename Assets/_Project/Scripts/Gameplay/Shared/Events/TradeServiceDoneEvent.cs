using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A service was finished and paid.</summary>
    public readonly struct TradeServiceDoneEvent
    {
        public TradeServiceDoneEvent(int dock, ServiceKind kind, int pay)
        {
            Dock = dock;
            Kind = kind;
            Pay = pay;
        }

        public int Dock { get; }

        public ServiceKind Kind { get; }

        /// <summary>Tally.</summary>
        public int Pay { get; }
    }
}
