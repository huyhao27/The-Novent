namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Port holds tracked while the key is down.</summary>
    public enum TradeWork
    {
        Cooling = 0,

        /// <summary>Recharging a ship; the moment of letting go decides.</summary>
        Service = 1,

        // These holds only drive shared sound loops.
        WasteSound = 2,
        HullSound = 3
    }
}
