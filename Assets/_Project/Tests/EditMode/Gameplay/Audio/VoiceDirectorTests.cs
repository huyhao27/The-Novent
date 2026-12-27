using Novent.Gameplay.Audio;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Audio
{
    public class VoiceDirectorTests
    {
        private FakeSpeech _speech;
        private CueSettings _settings;
        private VoiceDirector _voice;

        [SetUp]
        public void SetUp()
        {
            _speech = new FakeSpeech();
            _settings = new CueSettings();
            _voice = new VoiceDirector(_speech, _settings, () => 0f);
        }

        [Test]
        public void Show_LineStaysOnScreen_IsSpokenOnce()
        {
            _voice.Show("VO_A");
            _voice.Show("VO_A");
            _voice.Show("VO_B");

            Assert.That(_speech.Spoken, Is.EqualTo(new[] { "VO_A", "VO_B" }));
        }

        [Test]
        public void Show_LineLeaves_IsCutOff()
        {
            _voice.Show("VO_A");
            _voice.Show(null);

            Assert.That(_speech.IsSpeaking, Is.False);
        }

        [Test]
        public void Say_WhileADialogueIsOpen_StaysQuiet()
        {
            _voice.Show("VO_A");
            _speech.IsSpeaking = false;

            Assert.That(_voice.Say(LineGroup.OxygenLow), Is.False);
        }

        [Test]
        public void Say_WhileSomeoneSpeaks_OnlyLowOxygenBreaksIn()
        {
            _voice.Say(LineGroup.ProductReady);

            Assert.That(_voice.Say(LineGroup.ShipArrived), Is.False);
            Assert.That(_voice.Say(LineGroup.OxygenLow), Is.True);
        }

        [Test]
        public void Say_SameKindAgain_WaitsAndTakesAnotherLine()
        {
            _voice.Say(LineGroup.ProductReady);
            _speech.IsSpeaking = false;
            Assert.That(_voice.Say(LineGroup.ProductReady), Is.False);

            _voice.Step(_settings.LineGapSeconds + 1f);

            Assert.That(_voice.Say(LineGroup.ProductReady), Is.True);
            Assert.That(_speech.Spoken[1], Is.Not.EqualTo(_speech.Spoken[0]));
        }
    }
}
