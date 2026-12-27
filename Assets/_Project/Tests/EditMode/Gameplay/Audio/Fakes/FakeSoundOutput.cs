using System.Collections.Generic;
using Novent.Gameplay.Audio;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>Knows the sounds a test adds; every channel plays until the test ends it.</summary>
    internal sealed class FakeSoundOutput : ISoundOutput
    {
        private readonly Dictionary<string, SoundDef> _sounds = new();
        private readonly Dictionary<string, int> _variants = new();
        private readonly HashSet<string> _withoutClips = new();

        public List<Channel> Started { get; } = new();

        public void Add(SoundDef sound, int variants = 1)
        {
            _sounds[sound.Id] = sound;
            _variants[sound.Id] = variants;
        }

        public void LoseClips(string id)
        {
            _withoutClips.Add(id);
        }

        public Channel LastOf(string id)
        {
            return Started.FindLast(channel => channel.Id == id);
        }

        public bool IsHeard(string id)
        {
            return Started.Exists(channel => channel.Id == id && channel.IsPlaying);
        }

        public SoundDef Find(string id)
        {
            return id != null && _sounds.TryGetValue(id, out var sound) ? sound : null;
        }

        public int VariantCount(string id)
        {
            return _variants.TryGetValue(id, out var count) ? count : 0;
        }

        public bool HasClip(string id, int variant)
        {
            return variant < VariantCount(id) && !_withoutClips.Contains(id);
        }

        public int Start(SoundDef sound, int variant, bool isLoop, float volume, float pitch)
        {
            Started.Add(new Channel { Id = sound.Id, Variant = variant, IsPlaying = true, Volume = volume, Pitch = pitch });
            return Started.Count - 1;
        }

        public void Change(int channel, float volume, float pitch)
        {
            Started[channel].Volume = volume;
            Started[channel].Pitch = pitch;
        }

        public bool IsPlaying(int channel)
        {
            return Started[channel].IsPlaying;
        }

        public void Stop(int channel)
        {
            Started[channel].IsPlaying = false;
        }

        internal sealed class Channel
        {
            public string Id;
            public int Variant;
            public bool IsPlaying;
            public float Volume;
            public float Pitch;
        }
    }
}
