using System.Linq;
using Novent.Tests.UI.Fakes;
using Novent.UI.Menu;
using Novent.UI.Screens;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class SettingsPresenterTests
    {
        private const int PageCount = 4;

        private UiSettings _settings;
        private SettingsPresenter _screen;
        private bool _isFullScreen;

        [SetUp]
        public void SetUp()
        {
            _isFullScreen = true;
            _settings = new UiSettings(new UiSettingsData(), _ => { });
            _screen = new SettingsPresenter(
                new UiText(ShippedContent.Text()), new FakeHost(), _settings, () => _isFullScreen, v => _isFullScreen = v);
            _screen.Reset();
        }

        [Test]
        public void Build_EveryRowOfEveryPage_HasItsTexts()
        {
            for (var page = 0; page < PageCount; page++)
            {
                foreach (var row in _screen.Build().Items)
                {
                    _screen.Select(row.Id);
                    var model = _screen.Build();

                    Assert.That(row.Title, Does.Not.StartWith("ui."));
                    Assert.That(row.Value, Does.Not.StartWith("ui."));
                    Assert.That(model.DetailBody, Does.Not.StartWith("ui."));
                }
                _screen.TurnPage(1);
            }
        }

        [Test]
        public void TurnPage_GoesAroundAndSelectsTheFirstRow()
        {
            _screen.Select("scale");

            _screen.TurnPage(-1);

            var model = _screen.Build();
            Assert.That(model.Tabs.Single(tab => tab.IsSelected).Id, Is.EqualTo("support"));
            Assert.That(model.Items[0].IsSelected, Is.True);
            _screen.TurnPage(1);
            Assert.That(_screen.Build().Tabs[0].IsSelected, Is.True);
        }

        [Test]
        public void Build_KeyList_OnlyOnTheControlsPage()
        {
            Assert.That(_screen.Build().Lines, Is.Empty);

            _screen.SelectTab("controls");

            Assert.That(_screen.Build().Lines, Is.Not.Empty);
        }

        [Test]
        public void Step_Brightness_StopsAtItsEnds()
        {
            _screen.Select("brightness");
            for (var i = 0; i < 10; i++)
            {
                _screen.Step(1);
            }
            Assert.That(_settings.BrightnessPercent, Is.EqualTo(UiSettings.MaxBrightness));

            for (var i = 0; i < 10; i++)
            {
                _screen.Step(-1);
            }
            Assert.That(_settings.BrightnessPercent, Is.EqualTo(UiSettings.MinBrightness));
        }

        [Test]
        public void Step_Scale_StartsOverAfterTheLargest()
        {
            _screen.Select("scale");

            _screen.Step(1);
            Assert.That(_settings.ScalePercent, Is.EqualTo(110));
            _screen.Step(1);
            Assert.That(_settings.ScalePercent, Is.EqualTo(125));
            _screen.Step(1);
            Assert.That(_settings.ScalePercent, Is.EqualTo(90));
            _screen.Step(1);
            Assert.That(_settings.ScalePercent, Is.EqualTo(100));
        }

        [Test]
        public void Activate_ScaleOfValues_ChangesNothingButASwitchFlips()
        {
            _screen.Select("brightness");
            _screen.Activate("brightness");
            Assert.That(_settings.BrightnessPercent, Is.EqualTo(UiSettings.NormalBrightness));

            _screen.Select("full-screen");
            _screen.Activate("full-screen");

            Assert.That(_isFullScreen, Is.False);
        }

        [Test]
        public void ResetSelected_OnlyThatRowGoesBack()
        {
            _settings.BrightnessPercent = 90;
            _settings.MasterVolume = 30;
            _screen.Select("brightness");

            _screen.ResetSelected();

            Assert.That(_settings.BrightnessPercent, Is.EqualTo(UiSettings.NormalBrightness));
            Assert.That(_settings.MasterVolume, Is.EqualTo(30));
        }

        [Test]
        public void Step_VolumeRows_EachMovesItsOwnVolumeByTen()
        {
            _screen.SelectTab("sound");
            foreach (var id in new[] { "volume", "music", "effects", "warnings", "voice" })
            {
                _screen.Select(id);
                _screen.Step(-1);
            }

            Assert.That(_settings.MasterVolume, Is.EqualTo(70));
            Assert.That(_settings.MusicVolume, Is.EqualTo(60));
            Assert.That(_settings.EffectsVolume, Is.EqualTo(70));
            Assert.That(_settings.WarningsVolume, Is.EqualTo(80));
            Assert.That(_settings.VoiceVolume, Is.EqualTo(90));
        }

        [Test]
        public void Step_Hold_SwitchesToPressing()
        {
            _screen.SelectTab("controls");

            _screen.Step(1);

            Assert.That(_settings.IsTapToHold, Is.True);
        }
    }
}
