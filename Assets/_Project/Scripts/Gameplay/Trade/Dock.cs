using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class Dock : ITradeDock
    {
        public Dock(int index)
        {
            Index = index;
        }

        public int Index { get; }

        public Ship Ship { get; set; }

        public bool NeedsReset { get; set; }

        ITradeShip ITradeDock.Ship => Ship;
    }
}
