using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class Order : ITradeOrder
    {
        public Order(int id, int dock, MenuItem item, double patience)
        {
            Id = id;
            Dock = dock;
            Item = item;
            Max = patience;
            Left = patience;
        }

        public int Id { get; }

        public int Dock { get; }

        public MenuItem Item { get; }

        public double Left { get; set; }

        public double Max { get; }

        public string ProductKey => Item.ProductKey;

        public float Patience => (float)Left;

        public float PatienceMax => (float)Max;
    }
}
