using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Plays the mixer's sounds on a growing pool of AudioSources. All of them are 2D: the game is heard from
    /// the player's helmet, whatever the camera does.
    /// </summary>
    internal sealed class SourceOutput : ISoundOutput
    {
        // AudioSource counts from 0 (most important) to 256.
        private const int LowestPriority = 200;
        private const int PriorityStep = 10;

        private readonly SoundLibrary _library;
        private readonly Transform _root;
        private readonly List<AudioSource> _sources = new();
        private readonly Stack<int> _free = new();

        public SourceOutput(SoundLibrary library, Transform root)
        {
            _library = library;
            _root = root;
        }

        public SoundDef Find(string id)
        {
            return _library.Sound(id);
        }

        public int VariantCount(string id)
        {
            return _library.Sound(id)?.Clips.Count ?? 0;
        }

        public bool HasClip(string id, int variant)
        {
            var clips = _library.Sound(id)?.Clips;
            return clips != null && variant >= 0 && variant < clips.Count && clips[variant] != null;
        }

        public int Start(SoundDef sound, int variant, bool isLoop, float volume, float pitch)
        {
            var channel = _free.Count > 0 ? _free.Pop() : Create();
            var source = _sources[channel];
            source.clip = sound.Clips[variant];
            source.loop = isLoop;
            source.volume = volume;
            source.pitch = pitch;
            source.priority = LowestPriority - sound.Priority * PriorityStep;
            source.Play();
            return channel;
        }

        public void Change(int channel, float volume, float pitch)
        {
            _sources[channel].volume = volume;
            _sources[channel].pitch = pitch;
        }

        public bool IsPlaying(int channel)
        {
            return _sources[channel].isPlaying;
        }

        public void Stop(int channel)
        {
            _sources[channel].Stop();
            _sources[channel].clip = null;
            _free.Push(channel);
        }

        private int Create()
        {
            var source = new GameObject("Voice " + _sources.Count).AddComponent<AudioSource>();
            source.transform.SetParent(_root, false);
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            _sources.Add(source);
            return _sources.Count - 1;
        }
    }
}
