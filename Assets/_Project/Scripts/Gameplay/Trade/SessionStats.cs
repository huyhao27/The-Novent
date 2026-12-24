using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class SessionStats : ITradeStats
    {
        public int Goods { get; set; }

        public int Tips { get; set; }

        public int ServicePay { get; set; }

        public int Tally => Goods + Tips + ServicePay;

        public int ReputationChange { get; set; }

        public int OrdersTaken { get; set; }

        public int OrdersDelivered { get; set; }

        public int ShipsLeft { get; set; }

        public int ServicesAccepted { get; set; }

        public int ServicesDone { get; set; }

        public bool HasDisposedWaste { get; set; }

        public bool HasCooled { get; set; }

        public double HeatStopSeconds { get; set; }

        public double WasteStopSeconds { get; set; }

        public double CounterStopSeconds { get; set; }
    }
}
