namespace Novent.Gameplay.Shared.Audio
{
    /// <summary>Volumes the player chose on this machine, 0–100. Read every frame, so a change is heard at once.</summary>
    public interface IAudioLevels
    {
        int MasterVolume { get; }

        int MusicVolume { get; }

        int EffectsVolume { get; }

        int WarningsVolume { get; }

        int VoiceVolume { get; }
    }
}
