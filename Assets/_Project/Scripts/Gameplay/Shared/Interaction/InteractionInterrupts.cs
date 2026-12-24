namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>What breaks a hold besides letting go and leaving range.</summary>
    [System.Flags]
    public enum InteractionInterrupts
    {
        None = 0,

        /// <summary>Any hit that costs Oxy or stuns.</summary>
        AnyHit = 1,

        /// <summary>Only hits whose reaction says it interrupts interaction.</summary>
        HeavyHit = 2,

        Dash = 4
    }
}
