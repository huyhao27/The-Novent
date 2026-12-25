namespace Novent.Gameplay.Shared.Player
{
    public enum WalkPace
    {
        /// <summary>Walks first, breaks into a jog when the direction is held.</summary>
        Station = 0,

        /// <summary>Runs at once: a trade session is against the clock.</summary>
        Port = 1
    }
}
