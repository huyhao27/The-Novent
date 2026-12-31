using Novent.Core.Save;
using Novent.Gameplay.Shared.Visuals;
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

        [TestCase(75, 90)]
        [TestCase(105, 100)]
        [TestCase(120, 125)]
        [TestCase(150, 125)]
        [TestCase(int.MinValue, 90)]
        public void Load_RemovedScale_UsesTheNearestChoice(int saved, int expected)
        {
            Assert.That(Open(new UiSettingsData { scalePercent = saved }).ScalePercent, Is.EqualTo(expected));
        }

        [TestCase(90, 20f, 20f)]
        [TestCase(100, 22f, 22f)]
        [TestCase(110, 22f, 24f)]
        [TestCase(125, 26f, 33f)]
        public void TextSize_MenuText_ScalesWithRoundingAndMinimum(int percent, float size, float expected)
        {
            Assert.That(Open(new UiSettingsData { scalePercent = percent }).TextSize(size), Is.EqualTo(expected));
        }

        [Test]
        public void Load_ValuesOutOfRange_AreRepaired()
        {
            var settings = Open(new UiSettingsData
            {
                scalePercent = 300, brightnessPercent = 7, quality = (PictureQuality)9, masterVolume = 990, voiceVolume = -5
            });

            Assert.That(settings.ScalePercent, Is.EqualTo(125));
            Assert.That(settings.BrightnessPercent, Is.EqualTo(UiSettings.MinBrightness));
            Assert.That(settings.Quality, Is.EqualTo(PictureQuality.Best));
            Assert.That(settings.MasterVolume, Is.EqualTo(UiSettings.MaxVolume));
            Assert.That(settings.VoiceVolume, Is.Zero);
        }

        [TestCase(10, 80)]
        [TestCase(4, 40)]
        [TestCase(0, 0)]
        public void Load_FileWithTheOldVolume_KeepsWhatThePlayerChose(int old, int percent)
        {
            Assert.That(Open(new UiSettingsData { volume = old }).MasterVolume, Is.EqualTo(percent));
        }

        [Test]
        public void MasterVolume_ChangedAfterAnOldFile_IsNotOverruledByTheOldField()
        {
            var data = new UiSettingsData { volume = 4 };
            Open(data).MasterVolume = 100;

            Assert.That(Open(data).MasterVolume, Is.EqualTo(100));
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
            settings.MusicVolume = 20;

            var again = new UiSettings(OpenSlot(store));

            Assert.That(again.ScalePercent, Is.EqualTo(110));
            Assert.That(again.BrightnessPercent, Is.EqualTo(80));
            Assert.That(again.Quality, Is.EqualTo(PictureQuality.Best));
            Assert.That(again.IsTapToHold, Is.True);
            Assert.That(again.MusicVolume, Is.EqualTo(20));
        }

        private static SaveService OpenSlot(ISaveStore store)
        {
            var save = new SaveService(store);
            save.Load("settings");
            return save;
        }

        [TestCase(VisualIds.CharacterViet)]
        [TestCase(VisualIds.CharacterNiamh)]
        [TestCase(VisualIds.CharacterJonas)]
        [TestCase(VisualIds.CharacterMei)]
        public void Character_SavedChoice_RoundTrips(string character)
        {
            var store = new MemorySaveStore();
            var settings = new UiSettings(OpenSlot(store));
            settings.LocalCharacterId = character == VisualIds.CharacterViet ? VisualIds.CharacterMei : character;
            settings.LocalCharacterId = character;

            Assert.That(new UiSettings(OpenSlot(store)).LocalCharacterId, Is.EqualTo(character));
        }

        [TestCase("true", VisualIds.CharacterNiamh)]
        [TestCase("false", VisualIds.CharacterViet)]
        public void Character_VersionTwoSave_KeepsTheLegacyChoice(string legacy, string expected)
        {
            var store = new MemorySaveStore();
            store.Write("settings", "{\"version\":2,\"entries\":[{\"key\":\"ui\",\"json\":\"{\\\"isNiamh\\\":" + legacy + "}\"}]}");

            Assert.That(new UiSettings(OpenSlot(store)).LocalCharacterId, Is.EqualTo(expected));
        }

        private UiSettings Open(UiSettingsData data)
        {
            return new UiSettings(data, _ => _stored++);
        }
    }
}
