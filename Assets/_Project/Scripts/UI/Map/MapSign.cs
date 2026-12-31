namespace Novent.UI.Map
{
    /// <summary>What a mark on the map stands for.</summary>
    public enum MapSign
    {
        Home,
        Entrance,
        BeaconOn,
        BeaconOff,
        Cache,
        NookOpen,
        NookClosed,

        /// <summary>A name without a picture.</summary>
        Place,

        /// <summary>A box the crew came near: a small square.</summary>
        Container,

        /// <summary>An ore node the crew came near: a smaller, pale dot.</summary>
        Ore
    }
}
