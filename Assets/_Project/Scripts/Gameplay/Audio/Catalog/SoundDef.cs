using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>One sound: its clips and how it sits in the mix.</summary>
    [Serializable]
    public sealed class SoundDef
    {
        [SerializeField] private string _id;
        [SerializeField] private SoundGroup _group = SoundGroup.Effects;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("0–11. When every voice is taken, a sound may push out one of the same or a lower priority.")]
        [SerializeField] private int _priority;

        [Tooltip("Melodic sounds: played at their exact pitch. The others vary a little each time.")]
        [SerializeField] private bool _hasSteadyPitch;

        [Tooltip("Variants. Some sounds pick one at random, others by what happened, so the order matters.")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        public SoundDef()
        {
        }

        public SoundDef(string id, SoundGroup group, float volume, int priority, bool hasSteadyPitch = false)
        {
            _id = id;
            _group = group;
            _volume = volume;
            _priority = priority;
            _hasSteadyPitch = hasSteadyPitch;
        }

        public string Id => _id;

        public SoundGroup Group => _group;

        public float Volume => _volume;

        public int Priority => _priority;

        public bool HasSteadyPitch => _hasSteadyPitch;

        public IReadOnlyList<AudioClip> Clips => _clips;

        /// <summary>The same sound with other clips.</summary>
        public SoundDef With(AudioClip[] clips)
        {
            return new SoundDef(_id, _group, _volume, _priority, _hasSteadyPitch) { _clips = clips };
        }
    }
}
