using Novent.Gameplay.Audio;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Audio
{
    public class MixLevelsTests
    {
        [TestCase(0, 0f)]
        [TestCase(50, 0.25f)]
        [TestCase(100, 1f)]
        public void Gain_Percent_IsSquared(int percent, float gain)
        {
            Assert.That(MixLevels.Gain(percent), Is.EqualTo(gain).Within(0.0001f));
        }

        [Test]
        public void Follow_FirstSettings_ApplyWithoutAFade()
        {
            var levels = new MixLevels(new MixSettings());

            levels.Follow(new FakeAudioLevels { MasterVolume = 50, WarningsVolume = 50 });
            levels.Step(0.001f);

            Assert.That(levels.Of(SoundGroup.Effects), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(levels.Of(SoundGroup.Warnings), Is.EqualTo(0.0625f).Within(0.0001f));
        }

        [Test]
        public void Follow_ChangedWhilePlaying_ReachesTheNewLevel()
        {
            var settings = new FakeAudioLevels();
            var levels = new MixLevels(new MixSettings());
            levels.Follow(settings);
            levels.Step(0.02f);

            settings.EffectsVolume = 0;
            levels.Follow(settings);
            levels.Step(1f);

            Assert.That(levels.Of(SoundGroup.Effects), Is.Zero);
            Assert.That(levels.Of(SoundGroup.Voice), Is.EqualTo(1f));
        }

        [Test]
        public void Duck_LowersAllButTheVoice()
        {
            var mix = new MixSettings();
            var levels = new MixLevels(mix);

            levels.Duck(true);
            levels.Step(1f);

            Assert.That(levels.Of(SoundGroup.Voice), Is.EqualTo(1f));
            Assert.That(levels.Of(SoundGroup.Music), Is.EqualTo(mix.DuckLevel).Within(0.001f));
            Assert.That(levels.Of(SoundGroup.Warnings), Is.EqualTo(mix.DuckLevel).Within(0.001f));
        }
    }
}
