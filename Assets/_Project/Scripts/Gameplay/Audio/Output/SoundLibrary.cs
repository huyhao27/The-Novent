using System.Collections.Generic;

namespace Novent.Gameplay.Audio
{
    /// <summary>The catalog by id. Without a catalog every sound is unknown and therefore silent.</summary>
    internal sealed class SoundLibrary
    {
        private readonly Dictionary<string, SoundDef> _sounds = new();
        private readonly Dictionary<string, SoundDef> _phrases = new();
        private readonly Dictionary<string, List<MusicStem>> _songs = new();

        public SoundLibrary(SoundCatalog catalog)
        {
            if (catalog == null)
            {
                return;
            }
            foreach (var sound in catalog.Sounds)
            {
                _sounds[sound.Id] = sound;
            }
            foreach (var phrase in catalog.Phrases)
            {
                _phrases[phrase.Id] = phrase;
            }
            foreach (var stem in catalog.Stems)
            {
                if (stem.Clip == null)
                {
                    continue;
                }
                if (!_songs.TryGetValue(stem.Song, out var stems))
                {
                    stems = new List<MusicStem>();
                    _songs[stem.Song] = stems;
                }
                stems.Add(stem);
            }
        }

        public SoundDef Sound(string id)
        {
            return id != null && _sounds.TryGetValue(id, out var sound) ? sound : null;
        }

        public SoundDef Phrase(string id)
        {
            return _phrases.TryGetValue(id, out var phrase) ? phrase : null;
        }

        /// <summary>Null when the song has no files.</summary>
        public List<MusicStem> Stems(string song)
        {
            return _songs.TryGetValue(song, out var stems) ? stems : null;
        }
    }
}
