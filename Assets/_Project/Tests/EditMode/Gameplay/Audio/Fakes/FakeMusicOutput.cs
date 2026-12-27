using System.Collections.Generic;
using Novent.Gameplay.Audio;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeMusicOutput : IMusicOutput
    {
        public const float Length = 70f;

        public Dictionary<string, float> Layers { get; } = new();

        public List<string> Phrases { get; } = new();

        public string Song { get; private set; }

        public float Offset { get; private set; }

        public float Level { get; private set; }

        public float Cutoff { get; private set; }

        public double PhraseAt { get; private set; }

        /// <summary>When the first second of a started song falls.</summary>
        public double Origin { get; set; }

        public bool HasFiles { get; set; } = true;

        public float LengthOf(string song)
        {
            return HasFiles ? Length : 0f;
        }

        public double StartSong(string song, float offset)
        {
            Song = song;
            Offset = offset;
            return Origin;
        }

        public void SetLayer(string layer, float level, float seconds)
        {
            Layers[layer] = level;
        }

        public void StopSong(float seconds)
        {
            Song = null;
        }

        public void SetTone(float level, float cutoff)
        {
            Level = level;
            Cutoff = cutoff;
        }

        public int PhraseCount(string id)
        {
            return 3;
        }

        public void PlayPhrase(string id, int variant, double at)
        {
            Phrases.Add(id);
            PhraseAt = at;
        }

        public void StopAll()
        {
            Song = null;
        }
    }
}
