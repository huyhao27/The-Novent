namespace Novent.Gameplay.Audio
{
    /// <summary>What the song outside is doing.</summary>
    public enum VoidPhase
    {
        None = 0,
        Theme = 1,

        /// <summary>Everything but the theme.</summary>
        Rest = 2,
        Silence = 3
    }
}
