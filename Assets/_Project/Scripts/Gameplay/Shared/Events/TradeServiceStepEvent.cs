using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>One leak of a hull was sealed; the last one is followed by TradeServiceDoneEvent.</summary>
    public readonly struct TradeServiceStepEvent
    {
        public TradeServiceStepEvent(int dock, ServiceKind kind, int done, int total)
        {
            Dock = dock;
            Kind = kind;
            Done = done;
            Total = total;
        }

        public int Dock { get; }

        public ServiceKind Kind { get; }

        /// <summary>Leaks sealed so far, this one included.</summary>
        public int Done { get; }

        public int Total { get; }
    }
}
