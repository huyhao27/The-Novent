using Novent.Core.Save;
using Novent.UI.Menu;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class UiSettingsTests
    {
        private int _stored;

        [SetUp]
        public void SetUp()
        {
            _stored = 0;
        }

        [TestCase(0, 100)]
        [TestCase(1, 125)]
        public void Load_FileFromBeforePercents_KeepsTheChosenScale(int scaleIndex, int percent)
        {
            Assert.That(Open(new UiSettingsData { scaleIndex = scaleIndex }).ScalePercent, Is.EqualTo(percent));
        }

        [Test]
        public void ScalePercent_ChangedAfterAnOldFile_IsNotOverruledByTheOldField()
        {
            var data = new UiSettingsData { scaleIndex = 1 };
            Open(data).ScalePercent = 90;

            Assert.That(Open(data).ScalePercent, Is.EqualTo(90));
        }

        [Test]
        public void Load_ValuesOutOfRange_AreRepaired()
        {
            var settings = Open(new UiSettingsData
            {
                scalePercent = 300, brightnessPercent = 7, quality = (PictureQuality)9, volume = 99
            });

            Assert.That(settings.ScalePercent, Is.EqualTo(125));
            Assert.That(settings.BrightnessPercent, Is.EqualTo(UiSettings.MinBrightness));
            Assert.That(settings.Quality, Is.EqualTo(PictureQuality.Best));
            Assert.That(settings.Volume, Is.EqualTo(UiSettings.MaxVolume));
        }

        [Test]
        public void Defaults_ShowThePictureAsDesigned()
        {
            var settings = Open(new UiSettingsData());

            Assert.That(settings.Brightness, Is.EqualTo(1f));
            Assert.That(settings.DustShare, Is.EqualTo(1f));
            Assert.That(settings.HasLights, Is.True);
            Assert.That(settings.IsTapToHold, Is.False);
        }

        [TestCase(PictureQuality.Light, 0.4f, false)]
        [TestCase(PictureQuality.Balanced, 1f, true)]
        [TestCase(PictureQuality.Best, 1.6f, true)]
        public void Quality_SetsDustAndLights(PictureQuality quality, float dust, bool hasLights)
        {
            var settings = Open(new UiSettingsData { quality = quality });

            Assert.That(settings.DustShare, Is.EqualTo(dust));
            Assert.That(settings.HasLights, Is.EqualTo(hasLights));
        }

        [Test]
        public void Change_StoresAndTellsOnlyWhenSomethingChanged()
        {
            var settings = Open(new UiSettingsData());
            var told = 0;
            settings.Changed += () => told++;

            settings.IsFlickerReduced = true;
            settings.IsFlickerReduced = true;

            Assert.That(_stored, Is.EqualTo(1));
            Assert.That(told, Is.EqualTo(1));
        }

        [Test]
        public void Save_OpenedAgain_KeepsEveryChoice()
        {
            var store = new MemorySaveStore();
            var settings = new UiSettings(OpenSlot(store));
            settings.ScalePercent = 110;
            settings.BrightnessPercent = 80;
            settings.Quality = PictureQuality.Best;
            settings.IsTapToHold = true;

            var again = new UiSettings(OpenSlot(store));

            Assert.That(again.ScalePercent, Is.EqualTo(110));
            Assert.That(again.BrightnessPercent, Is.EqualTo(80));
            Assert.That(again.Quality, Is.EqualTo(PictureQuality.Best));
            Assert.That(again.IsTapToHold, Is.True);
        }

        private static SaveService OpenSlot(ISaveStore store)
        {
            var save = new SaveService(store);
            save.Load("settings");
            return save;
        }

        private UiSettings Open(UiSettingsData data)
        {
            return new UiSettings(data, _ => _stored++);
        }
    }
}
