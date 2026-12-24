using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>How many of a product the crew plans to sell.</summary>
    [Serializable]
    public struct MenuLine
    {
        /// <summary>Product id, plus ":stars" for specimen products (0 = dead).</summary>
        public string ProductKey;
        public int Quantity;
    }
}
