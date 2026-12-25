namespace Novent.Gameplay.TradeViews
{
    /// <summary>What just happened at a dock.</summary>
    public enum DockMoment
    {
        None = 0,

        /// <summary>The next puff of a ship slowing down.</summary>
        Retro = 1,

        Docked = 2,

        Leaving = 3
    }
}
