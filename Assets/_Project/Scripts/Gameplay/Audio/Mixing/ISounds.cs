namespace Novent.Gameplay.Audio
{
    /// <summary>What the triggers ask for. Ids are in SoundIds.</summary>
    public interface ISounds
    {
        /// <param name="variant">Index of the clip, or SoundMixer.AnyVariant for a random one.</param>
        /// <param name="replaces">A sound this one stands in for when both come at the same moment.</param>
        /// <returns>False when nothing was played.</returns>
        bool Play(string id, int variant = SoundMixer.AnyVariant, float volume = 1f, float pitch = 1f, string replaces = null);

        /// <summary>Call every frame with the wanted volume; 0 stops the loop.</summary>
        /// <param name="seconds">How fast volume changes are followed.</param>
        void Loop(string id, float volume, float pitch = 1f, int variant = 0, float seconds = 0.12f);

        void LoopLayer(string id, string key, float volume, float pitch, float seconds) { }
    }
}
