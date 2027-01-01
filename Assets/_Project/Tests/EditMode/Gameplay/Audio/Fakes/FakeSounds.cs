using System.Collections.Generic;
using Novent.Gameplay.Audio;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>Notes what the triggers ask for.</summary>
    internal sealed class FakeSounds : ISounds
    {
        public List<string> Played { get; } = new();

        public Dictionary<string, float> Loops { get; } = new();

        public Dictionary<string, int> LoopVariants { get; } = new();

        public Dictionary<string, (float Volume, float Pitch, float Fade)> Layers { get; } = new();

        public void LoopLayer(string id, string key, float volume, float pitch, float seconds)
        {
            Layers[key] = (volume, pitch, seconds);
        }

        public int LastVariant { get; private set; }

        public float LastVolume { get; private set; }

        public float LastPitch { get; private set; }

        public string LastReplaced { get; private set; }

        public bool Play(string id, int variant = SoundMixer.AnyVariant, float volume = 1f, float pitch = 1f, string replaces = null)
        {
            Played.Add(id);
            LastVariant = variant;
            LastVolume = volume;
            LastPitch = pitch;
            LastReplaced = replaces;
            return true;
        }

        public void Loop(string id, float volume, float pitch = 1f, int variant = 0, float seconds = 0.12f)
        {
            Loops[id] = volume;
            LoopVariants[id] = variant;
        }
    }
}
