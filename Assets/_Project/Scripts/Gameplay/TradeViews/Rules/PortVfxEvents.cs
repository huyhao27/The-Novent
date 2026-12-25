namespace Novent.Gameplay.TradeViews
{
    /// <summary>Events of VfxProfile.csv that happen in the port.</summary>
    public static class PortVfxEvents
    {
        /// <summary>A ship slows down, puffing towards the dock.</summary>
        public const string ShipRetro = "ship:retro";

        public const string ShipDocked = "ship:docked";

        public const string ShipLeave = "ship:leave";

        /// <summary>Results of ShipDocked: a clamp closes on each side, and the ship comes to rest.</summary>
        public const string Clamp = "Clamp";
        public const string Settle = "Settle";
    }
}
