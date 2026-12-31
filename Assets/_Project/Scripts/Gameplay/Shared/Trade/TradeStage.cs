namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Which activities a session has unlocked.</summary>
    public enum TradeStage
    {
        Tutorial = 0,

        /// <summary>The port is unrepaired: one dock sells hull patches only (G79).</summary>
        Temporary = 3,
        Stage1 = 1,
        Stage2 = 2
    }
}
