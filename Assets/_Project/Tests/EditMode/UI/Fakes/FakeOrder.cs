using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.UI.Fakes
{
    /// <summary>An order, and the menu line it came from.</summary>
    internal sealed class FakeOrder : ITradeOrder, ITradeMenuItem
    {
        public FakeOrder(string productKey, int dock = 0, int remaining = 1)
        {
            ProductKey = productKey;
            Dock = dock;
            Remaining = remaining;
        }

        public string ProductKey { get; }

        public int Dock { get; }

        public int Remaining { get; }

        public int Id => 0;

        public float Patience => 1f;

        public float PatienceMax => 1f;

        public int Limit => 1;

        public int Sold => 0;

        public int Reserved => 0;
    }
}
