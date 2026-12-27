using System;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>One layer of a song. All stems of a song are equally long and loop together.</summary>
    [Serializable]
    public sealed class MusicStem
    {
        [SerializeField] private string _song;
        [SerializeField] private string _layer;

        [Tooltip("Files are stored at full level; this brings the layer back to its place in the song.")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;
        [SerializeField] private AudioClip _clip;

        public MusicStem()
        {
        }

        public MusicStem(string song, string layer, float volume, AudioClip clip)
        {
            _song = song;
            _layer = layer;
            _volume = volume;
            _clip = clip;
        }

        public string Song => _song;

        public string Layer => _layer;

        public float Volume => _volume;

        public AudioClip Clip => _clip;
    }
}
