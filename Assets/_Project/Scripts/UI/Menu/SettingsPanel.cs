using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.UI.Menu.Opening;
using Novent.UI.Screens;
using TMPro;
using UnityEngine;

namespace Novent.UI.Menu
{
    public sealed class SettingsPanel : ScreenPanel
    {
        private SettingsPresenter _settings;
        private bool _wasFullScreen;
        private TextMeshProUGUI _filmCredit;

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

        protected override void Render(ScreenModel model)
        {
            base.Render(model);
            if (_filmCredit == null)
            {
                _filmCredit = OpeningFilmPanel.Label(transform, "Opening music credit", Panels.FilmFont);
                var rect = _filmCredit.rectTransform;
                rect.anchorMin = new Vector2(0.1f, 0);
                rect.anchorMax = new Vector2(0.9f, 0);
                rect.offsetMin = new Vector2(0, 16);
                rect.offsetMax = new Vector2(0, 80);
                _filmCredit.text = Services.Get<IGameText>().Get("ui.intro.music-credit");
            }
            _filmCredit.fontSize = Services.Get<UiSettings>().TextSize(20);
            _filmCredit.gameObject.SetActive(_settings.IsSoundPage);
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
