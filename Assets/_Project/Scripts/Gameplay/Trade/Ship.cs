using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class Ship : ITradeShip
    {
        public Ship(int id, string typeId)
        {
            Id = id;
            TypeId = typeId;
        }

        public int Id { get; }

        public string TypeId { get; internal set; }

        public string ProfessionId { get; internal set; }

        public bool IsRepaired { get; internal set; }

        /// <summary>-1 while it waits outside.</summary>
        public int Dock { get; set; } = -1;

        public ShipState State { get; set; }

        public double Timer { get; set; }

        /// <summary>Seconds spent queued outside.</summary>
        public double Waited { get; set; }

        /// <summary>Picked and reserved when the ship is called to a dock.</summary>
        public MenuItem Item { get; set; }

        public Order Order { get; set; }

        public ShipService Service { get; set; }

        internal float DisplayAge { get; set; }

        public float TimeLeft => (float)System.Math.Max(0d, Timer - DisplayAge);

        string ITradeShip.ProductId => Item?.Product.ProductId;

        ITradeOrder ITradeShip.Order => Order;

        ITradeService ITradeShip.Service => Service;
    }
}
