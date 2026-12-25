using Novent.Core;
using Novent.Gameplay.Shared.Input;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class SettingsPanel : ScreenPanel
    {
        private SettingsPresenter _settings;
        private bool _wasFullScreen;

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            _settings = new SettingsPresenter(
                text, this, Services.Get<UiSettings>(), () => GameWindow.IsFullScreen, GameWindow.SetFullScreen);
            return _settings;
        }

        protected override void OnOpened()
        {
            base.OnOpened();
            _wasFullScreen = GameWindow.IsFullScreen;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            // The window changes a frame after it was asked to, and Alt+Enter changes it from outside.
            if (_wasFullScreen != GameWindow.IsFullScreen)
            {
                _wasFullScreen = GameWindow.IsFullScreen;
                Rebuild();
            }
            if (!Services.TryGet(out IGameInput input))
            {
                return;
            }
            var page = (input.WasPressed(InputCommand.NextPage) ? 1 : 0)
                - (input.WasPressed(InputCommand.PreviousPage) ? 1 : 0);
            if (page != 0)
            {
                _settings.TurnPage(page);
                Rebuild();
                FocusDefault();
            }
            else if (input.WasPressed(InputCommand.ResetSetting))
            {
                _settings.ResetSelected();
                Rebuild();
            }
        }
    }
}
