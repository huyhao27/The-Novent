namespace Novent.Gameplay.Audio
{
    /// <summary>The one voice channel: a new line cuts the last one off.</summary>
    public interface ISpeech
    {
        bool IsSpeaking { get; }

        /// <returns>False when the line has no recording or the voice volume is 0.</returns>
        bool Speak(string lineId);

        bool SpeakGuest(string lineId) => Speak(lineId);

        void StopSpeaking();
    }
}
