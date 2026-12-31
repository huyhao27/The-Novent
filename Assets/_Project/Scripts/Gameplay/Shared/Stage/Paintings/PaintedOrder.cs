namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Where the flat pictures of a place lie: a higher band covers a lower one.</summary>
    public struct PaintedOrder
    {
        public int OutsideBand;

        /// <summary>The floor itself.</summary>
        public int BaseBand;

        /// <summary>What else lies flat or hangs on the walls.</summary>
        public int FloorBand;

        /// <summary>0–2, breaks a tie of standing pieces between places.</summary>
        public int StandingBias;
    }
}
