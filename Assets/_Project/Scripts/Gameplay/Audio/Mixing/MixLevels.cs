using Novent.Gameplay.Shared.Audio;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>The volume settings as gains, and the ducking under speech.</summary>
    public sealed class MixLevels
    {
        private const int GroupCount = 4;

        private readonly MixSettings _settings;
        private readonly Fader[] _groups = new Fader[GroupCount];
        private Fader _master;
        private Fader _duck = new(1f);
        private bool _isSet;

        public MixLevels(MixSettings settings)
        {
            _settings = settings;
            _master = new Fader(1f);
            for (var i = 0; i < GroupCount; i++)
            {
                _groups[i] = new Fader(1f);
            }
        }

        public bool IsMusicOff { get; private set; }

        public bool IsVoiceOff { get; private set; }

        /// <summary>Percent to gain; squared, because loudness is not heard linearly.</summary>
        public static float Gain(int percent)
        {
            var share = Mathf.Clamp01(percent / 100f);
            return share * share;
        }

        public void Follow(IAudioLevels levels)
        {
            if (levels == null)
            {
                return;
            }
            IsMusicOff = levels.MusicVolume <= 0 || levels.MasterVolume <= 0;
            IsVoiceOff = levels.VoiceVolume <= 0;
            // The first settings are there from the start, not faded to.
            var seconds = _isSet ? _settings.VolumeSeconds : 0f;
            _isSet = true;
            _master.To(Gain(levels.MasterVolume), seconds);
            _groups[(int)SoundGroup.Music].To(Gain(levels.MusicVolume), seconds);
            _groups[(int)SoundGroup.Effects].To(Gain(levels.EffectsVolume), seconds);
            _groups[(int)SoundGroup.Warnings].To(Gain(levels.WarningsVolume), seconds);
            _groups[(int)SoundGroup.Voice].To(Gain(levels.VoiceVolume), seconds);
        }

        public void Duck(bool isSpeaking)
        {
            _duck.To(isSpeaking ? _settings.DuckLevel : 1f, isSpeaking ? _settings.DuckSeconds : _settings.UnduckSeconds);
        }

        public void Step(float deltaTime)
        {
            _master.Step(deltaTime);
            _duck.Step(deltaTime);
            for (var i = 0; i < GroupCount; i++)
            {
                _groups[i].Step(deltaTime);
            }
        }

        /// <summary>Gain of everything in a group right now.</summary>
        public float Of(SoundGroup group)
        {
            return _master.Value * _groups[(int)group].Value * (group == SoundGroup.Voice ? 1f : _duck.Value);
        }
    }
}
