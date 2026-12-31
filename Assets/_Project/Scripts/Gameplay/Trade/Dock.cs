using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class Dock : ITradeDock
    {
        public Dock(int index, bool isClosed = false)
        {
            Index = index;
            IsClosed = isClosed;
        }

        public int Index { get; }

        public bool IsClosed { get; }

        public Ship Ship { get; set; }

        public bool NeedsReset { get; set; }

        ITradeShip ITradeDock.Ship => Ship;
    }
}
