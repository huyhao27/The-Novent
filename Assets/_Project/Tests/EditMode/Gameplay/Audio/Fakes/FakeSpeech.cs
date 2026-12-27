using System.Collections.Generic;
using Novent.Gameplay.Audio;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeSpeech : ISpeech
    {
        public List<string> Spoken { get; } = new();

        public bool IsSpeaking { get; set; }

        public bool Speak(string lineId)
        {
            Spoken.Add(lineId);
            IsSpeaking = true;
            return true;
        }

        public void StopSpeaking()
        {
            IsSpeaking = false;
        }
    }
}
