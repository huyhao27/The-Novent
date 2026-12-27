namespace Novent.Gameplay.Audio
{
    /// <summary>The players behind the music rules. Levels are 0–1 before the volume settings.</summary>
    public interface IMusicOutput
    {
        /// <summary>Seconds of one round; 0 when the song has no files.</summary>
        float LengthOf(string song);

        /// <summary>Starts every layer of a song silently, at the given second of it.</summary>
        /// <returns>The time its first second falls on, for lining phrases up.</returns>
        double StartSong(string song, float offset);

        void SetLayer(string layer, float level, float seconds);

        /// <summary>Fades the running song out and forgets it.</summary>
        void StopSong(float seconds);

        /// <summary>Level and low-pass cutoff of all music.</summary>
        void SetTone(float level, float cutoff);

        int PhraseCount(string id);

        void PlayPhrase(string id, int variant, double at);

        /// <summary>Cuts songs and phrases, for when the music is switched off.</summary>
        void StopAll();
    }
}
