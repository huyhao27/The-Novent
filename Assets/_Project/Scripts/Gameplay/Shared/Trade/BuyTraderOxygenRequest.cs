using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Buys the trader's oxygen bottle on the report screen.</summary>
    [Serializable]
    public struct BuyTraderOxygenRequest
    {
        public int Day;
        public int OxygenSold;
    }
}
