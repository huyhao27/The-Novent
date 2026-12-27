namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>What a ship wants done, each its own small game. Saved as a bit: append only.</summary>
    public enum ServiceKind
    {
        /// <summary>Hold to charge, let go inside the bright zone.</summary>
        Recharge = 0,
        /// <summary>Hold at every leak along the edge of the dock.</summary>
        Hull = 1,
        /// <summary>Pick the faulty module on a board.</summary>
        Diagnosis = 2
    }
}
