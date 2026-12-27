using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Every sound of the game. Filled by Novent/Audio/Rebuild Sound Catalog, which keeps volumes and
    /// priorities that were tuned here.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Audio/Sound Catalog", fileName = ResourcesPath)]
    public sealed class SoundCatalog : ScriptableObject
    {
        public const string ResourcesPath = "SoundCatalog";

        [SerializeField] private List<SoundDef> _sounds = new();
        [SerializeField] private List<SoundDef> _phrases = new();
        [SerializeField] private List<MusicStem> _stems = new();

        /// <summary>Effects, ambience and voice lines.</summary>
        public IReadOnlyList<SoundDef> Sounds => _sounds;

        /// <summary>Short answers the music gives to something that happened.</summary>
        public IReadOnlyList<SoundDef> Phrases => _phrases;

        public IReadOnlyList<MusicStem> Stems => _stems;

        public void SetGenerated(List<SoundDef> sounds, List<SoundDef> phrases, List<MusicStem> stems)
        {
            _sounds = sounds;
            _phrases = phrases;
            _stems = stems;
        }
    }
}
