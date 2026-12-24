using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class ShipService : ITradeService
    {
        public ShipService(ServiceTiming timing, double patience)
        {
            Timing = timing;
            Left = patience;
            Max = patience;
        }

        public ServiceTiming Timing { get; set; }

        public ServiceState State { get; set; }

        public double Done { get; set; }

        public double Left { get; set; }

        public double Max { get; }

        public float Progress => (float)System.Math.Min(1d, Done);

        public float Patience => (float)Left;

        public float PatienceMax => (float)Max;
    }
}
