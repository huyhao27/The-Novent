using Novent.Gameplay.Shared.Audio;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeAudioLevels : IAudioLevels
    {
        public int MasterVolume { get; set; } = 100;

        public int MusicVolume { get; set; } = 100;

        public int EffectsVolume { get; set; } = 100;

        public int WarningsVolume { get; set; } = 100;

        public int VoiceVolume { get; set; } = 100;
    }
}
