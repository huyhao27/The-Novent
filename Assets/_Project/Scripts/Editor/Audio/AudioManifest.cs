using System;

namespace Novent.Editor.Audio
{
    /// <summary>audio-manifest.json as written by Tools/Audio/export-audio.mjs. Read by JsonUtility.</summary>
    [Serializable]
    internal sealed class AudioManifest
    {
        public Sound[] sounds = Array.Empty<Sound>();
        public string[] voices = Array.Empty<string>();
        public Music music = new();

        [Serializable]
        internal sealed class Sound
        {
            public string id;
            public bool isLoop;
            public string[] files = Array.Empty<string>();
        }

        [Serializable]
        internal sealed class Music
        {
            public Stem[] stems = Array.Empty<Stem>();
            public Phrase[] phrases = Array.Empty<Phrase>();
        }

        [Serializable]
        internal sealed class Stem
        {
            public string id;
            public string song;
            public string layer;
            public float gain;
        }

        [Serializable]
        internal sealed class Phrase
        {
            public string id;
            public float gain;
            public string[] files = Array.Empty<string>();
        }
    }
}
