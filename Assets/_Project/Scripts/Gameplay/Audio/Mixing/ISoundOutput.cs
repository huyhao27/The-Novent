namespace Novent.Gameplay.Audio
{
    /// <summary>The players behind the mixer, so the mixing rules run without an engine.</summary>
    public interface ISoundOutput
    {
        /// <summary>Null when the catalog does not know the id.</summary>
        SoundDef Find(string id);

        int VariantCount(string id);

        /// <summary>False when the clip is missing, which is silence and not an error.</summary>
        bool HasClip(string id, int variant);

        /// <summary>Starts a clip and returns its channel.</summary>
        int Start(SoundDef sound, int variant, bool isLoop, float volume, float pitch);

        void Change(int channel, float volume, float pitch);

        /// <summary>False once a clip played to its end.</summary>
        bool IsPlaying(int channel);

        void Stop(int channel);
    }
}
