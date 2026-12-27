using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>One AudioSource of the music with the low-pass filter all music goes through. Reused.</summary>
    internal sealed class MusicSource
    {
        private readonly AudioSource _source;
        private readonly AudioLowPassFilter _filter;
        private float _gain;

        public MusicSource(Transform root)
        {
            var owner = new GameObject("Music");
            owner.transform.SetParent(root, false);
            _source = owner.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.priority = 0;
            _filter = owner.AddComponent<AudioLowPassFilter>();
            _filter.enabled = false;
        }

        /// <summary>Null for a phrase.</summary>
        public string Layer { get; private set; }

        public Fader Level;

        /// <summary>When the last note is over; phrases only.</summary>
        public double EndsAt { get; private set; }

        public void PlayStem(MusicStem stem, double at, float offset)
        {
            Layer = stem.Layer;
            _gain = stem.Volume;
            Level = new Fader(0f);
            _source.volume = 0f;
            _source.clip = stem.Clip;
            _source.loop = true;
            _source.time = Mathf.Clamp(offset, 0f, Mathf.Max(0f, stem.Clip.length - 0.01f));
            _source.PlayScheduled(at);
        }

        public void PlayPhrase(AudioClip clip, float volume, double at)
        {
            Layer = null;
            _gain = volume;
            Level = new Fader(1f);
            _source.clip = clip;
            _source.loop = false;
            _source.time = 0f;
            _source.PlayScheduled(at);
            EndsAt = at + clip.length;
        }

        public void Apply(float gain, float cutoff, bool isFiltered)
        {
            _source.volume = gain * _gain * Level.Value;
            _filter.enabled = isFiltered;
            if (isFiltered)
            {
                _filter.cutoffFrequency = cutoff;
            }
        }

        public void Stop()
        {
            _source.Stop();
            _source.clip = null;
        }
    }
}
