namespace Novent.Gameplay.Audio
{
    /// <summary>One sound that is playing or fading out. Reused.</summary>
    internal sealed class SoundVoice
    {
        public SoundDef Sound;
        public int Channel;
        public int Variant;
        public string LoopKey;
        public bool IsLoop;
        public double StartedAt;

        /// <summary>When its fade-out is over.</summary>
        public double EndsAt;
        public Fader Volume;
        public Fader Pitch;
    }
}
