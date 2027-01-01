using Novent.Gameplay.Audio;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Audio
{
    public class SoundMixerTests
    {
        private const float Middle = 0.5f;

        private FakeSoundOutput _output;
        private MixSettings _settings;
        private SoundMixer _mixer;
        private float _random;

        [SetUp]
        public void SetUp()
        {
            _random = Middle;
            _output = new FakeSoundOutput();
            _output.Add(new SoundDef("low", SoundGroup.Effects, 1f, 1));
            _output.Add(new SoundDef("mid", SoundGroup.Effects, 1f, 5));
            _output.Add(new SoundDef("high", SoundGroup.Effects, 1f, 9));
            _output.Add(new SoundDef("melody", SoundGroup.Effects, 1f, 5, true));
            _output.Add(new SoundDef("takes", SoundGroup.Effects, 1f, 5), 3);
            _output.Add(new SoundDef("hum", SoundGroup.Effects, 0.5f, 0), 2);
            _output.Add(new SoundDef("line", SoundGroup.Voice, 1f, SoundTable.VoicePriority, true));
            _output.Add(new SoundDef("next-line", SoundGroup.Voice, 1f, SoundTable.VoicePriority, true));
            _settings = new MixSettings { MaxVoices = 2 };
            _mixer = new SoundMixer(_output, new MixLevels(_settings), _settings, () => _random);
        }

        [Test]
        public void Play_EveryVoiceTaken_TheLeastImportantMakesRoom()
        {
            _mixer.Play("high");
            _mixer.Play("low");

            Assert.That(_mixer.Play("mid"), Is.True);
            Wait(0.1f);

            Assert.That(_output.IsHeard("low"), Is.False);
            Assert.That(_output.IsHeard("high"), Is.True);
            Assert.That(_mixer.VoiceCount, Is.EqualTo(2));
        }

        [Test]
        public void Play_EveryVoiceTakenByMoreImportantOnes_IsNotHeard()
        {
            _mixer.Play("high");
            _mixer.Play("mid");

            Assert.That(_mixer.Play("low"), Is.False);
            Assert.That(_output.LastOf("low"), Is.Null);
        }

        [Test]
        public void Play_OnlyLoopsAreLessImportant_LoopStays()
        {
            _mixer.Loop("hum", 1f);
            _mixer.Play("high");

            Assert.That(_mixer.Play("mid"), Is.False);
            Wait(0.1f);

            Assert.That(_output.IsHeard("hum"), Is.True);
        }

        [Test]
        public void Play_VoiceEnded_FreesItsPlace()
        {
            _mixer.Play("high");
            _output.LastOf("high").IsPlaying = false;

            Wait(0.1f);

            Assert.That(_mixer.VoiceCount, Is.Zero);
        }

        [Test]
        public void Play_AgainInTheSameMoment_IsOneSound()
        {
            Assert.That(_mixer.Play("mid"), Is.True);
            Assert.That(_mixer.Play("mid"), Is.False);
            Wait(0.1f);
            Assert.That(_mixer.Play("mid"), Is.True);
        }

        [Test]
        public void Play_ManyCopies_KeepsAFewAndLowersThem()
        {
            _settings.MaxVoices = 24;
            for (var i = 0; i < 6; i++)
            {
                _mixer.Play("mid");
                Wait(0.05f);
            }

            Assert.That(_mixer.VoiceCount, Is.EqualTo(_settings.MaxCopies));
            Assert.That(_output.LastOf("mid").Volume, Is.EqualTo(0.5f).Within(0.01f));
        }

        [Test]
        public void Play_Crowded_IsThinnedOut()
        {
            _settings.MaxVoices = 24;
            var heard = 0;
            for (var i = 0; i < 20; i++)
            {
                heard += _mixer.Play("mid") ? 1 : 0;
                Wait(0.04f);
            }

            Assert.That(heard, Is.InRange(_settings.CrowdPerSecond, _settings.CrowdPerSecond + 1));
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(0.9999999f)]
        public void Play_AnyVariant_NeverTheSameTwiceInARow(float random)
        {
            _random = random;
            _settings.MaxVoices = 24;
            var last = -1;
            for (var i = 0; i < 6; i++)
            {
                _mixer.Play("takes");
                var variant = _output.LastOf("takes").Variant;
                Assert.That(variant, Is.InRange(0, 2).And.Not.EqualTo(last));
                last = variant;
                Wait(0.2f);
            }
        }

        [Test]
        public void Play_Pitch_VariesExceptForMelodies()
        {
            _random = 0f;

            _mixer.Play("mid");
            _mixer.Play("melody");

            Assert.That(_output.LastOf("mid").Pitch, Is.EqualTo(1f - _settings.PitchSpread).Within(0.0001f));
            Assert.That(_output.LastOf("melody").Pitch, Is.EqualTo(1f));
        }

        [Test]
        public void Play_ReplacesASound_InEitherOrder()
        {
            _mixer.Play("mid");
            _mixer.Play("melody", replaces: "mid");
            Wait(0.1f);
            Assert.That(_output.IsHeard("mid"), Is.False);

            _mixer.Play("melody", replaces: "mid");
            Assert.That(_mixer.Play("mid"), Is.False);
        }

        [Test]
        public void Play_UnknownOrWithoutFile_IsSilent()
        {
            _output.LoseClips("mid");

            Assert.That(_mixer.Play("nothing"), Is.False);
            Assert.That(_mixer.Play("mid"), Is.False);
            Assert.That(_mixer.Play("takes", 9), Is.False);
            Assert.DoesNotThrow(() => _mixer.Loop("nothing", 1f));
            Assert.That(_mixer.Speak("nothing"), Is.False);
            _output.LoseClips("line");
            Assert.That(_mixer.Speak("line"), Is.False);
            Assert.That(_mixer.SpeakGuest("line"), Is.False);
            Assert.DoesNotThrow(() => _mixer.LoopLayer("nothing", "room.2", 1f, 0.83f, 0.6f));
            Assert.That(_output.Started, Is.Empty);
        }

        [Test]
        public void LoopLayer_UsesTheSameCatalogClipAndFadesIndependently()
        {
            _mixer.Loop("hum", 1f, seconds: 0.6f);
            _mixer.LoopLayer("hum", "hum.2", 1f, 0.83f, 0.6f);
            Wait(0.6f);
            Assert.That(_output.Started, Has.Count.EqualTo(2));
            Assert.That(_output.Started[0].Pitch, Is.EqualTo(1f));
            Assert.That(_output.Started[1].Pitch, Is.EqualTo(0.83f));

            _mixer.Loop("hum", 0f, seconds: 0.6f);
            var before = _output.Started[0].Volume;
            Wait(0.6f);
            Assert.That(_output.Started[0].Volume, Is.LessThan(before));
            Assert.That(_output.Started[1].Volume, Is.GreaterThan(_output.Started[0].Volume));
        }

        [Test]
        public void Loop_CalledEveryFrame_IsOneVoiceThatFollowsVolumeAndPitch()
        {
            for (var i = 0; i < 100; i++)
            {
                _mixer.Loop("hum", 0.5f, 1.2f);
                Wait(0.02f);
            }

            Assert.That(_output.Started, Has.Count.EqualTo(1));
            Assert.That(_output.Started[0].Volume, Is.EqualTo(0.25f).Within(0.01f));
            Assert.That(_output.Started[0].Pitch, Is.EqualTo(1.2f).Within(0.01f));
        }

        [Test]
        public void Loop_VolumeZero_FadesOutAndStops()
        {
            _mixer.Loop("hum", 1f);
            Wait(1f);

            _mixer.Loop("hum", 0f);
            Assert.That(_output.IsHeard("hum"), Is.True);
            Wait(1f);

            Assert.That(_output.IsHeard("hum"), Is.False);
        }

        [Test]
        public void Loop_OtherVariant_CrossFades()
        {
            _mixer.Loop("hum", 1f);
            Wait(1f);

            _mixer.Loop("hum", 1f, variant: 1);

            Assert.That(_output.Started, Has.Count.EqualTo(2));
            Assert.That(_output.Started[0].IsPlaying, Is.True);
            Wait(3f);
            Assert.That(_output.Started[0].IsPlaying, Is.False);
            Assert.That(_output.Started[1].IsPlaying, Is.True);
        }

        [Test]
        public void Speak_LowersEverythingElseUntilTheLineIsOver()
        {
            _mixer.Loop("hum", 1f);
            _mixer.Speak("line");
            Wait(2f);
            Assert.That(_output.LastOf("hum").Volume, Is.EqualTo(0.5f * _settings.DuckLevel).Within(0.01f));
            Assert.That(_output.LastOf("line").Volume, Is.EqualTo(1f));

            _output.LastOf("line").IsPlaying = false;
            Wait(3f);

            Assert.That(_mixer.IsSpeaking, Is.False);
            Assert.That(_output.LastOf("hum").Volume, Is.EqualTo(0.5f).Within(0.01f));
        }

        [Test]
        public void Speak_AnotherLine_CutsTheFirstAndStaysDucked()
        {
            _mixer.Speak("line");
            _mixer.Speak("next-line");
            Wait(1f);

            Assert.That(_output.IsHeard("line"), Is.False);
            Assert.That(_mixer.IsSpeaking, Is.True);
            Assert.That(_mixer.Levels.Of(SoundGroup.Effects), Is.EqualTo(_settings.DuckLevel).Within(0.01f));
        }

        private void Wait(float seconds)
        {
            for (var left = seconds; left > 0.0001f; left -= 0.01f)
            {
                _mixer.Step(0.01f);
            }
        }
    }
}
