namespace Novent.Gameplay.Shared.Input
{
    /// <summary>How this machine's player wants to hold keys. Look it up through Services; missing = hold.</summary>
    public interface IHoldMode
    {
        /// <summary>One press starts what normally needs the key held, the next press stops it.</summary>
        bool IsTapToHold { get; }
    }
}
