using UnityEngine;

namespace Novent.Gameplay.Audio
{
    [CreateAssetMenu(menuName = "Novent/Audio/Sound Config", fileName = "SoundConfig")]
    public sealed class SoundConfig : ScriptableObject
    {
        [SerializeField] private MixSettings _mix = new();
        [SerializeField] private MusicSettings _music = new();
        [SerializeField] private CueSettings _cues = new();

        public MixSettings Mix => _mix;

        public MusicSettings Music => _music;

        public CueSettings Cues => _cues;
    }
}
