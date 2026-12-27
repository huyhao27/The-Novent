namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Why a lamp changes; each reason is counted on its own.</summary>
    public enum LampChange
    {
        Flicker,
        SwitchOn,

        /// <summary>The thing the lamp belongs to is breaking.</summary>
        Damage
    }
}
