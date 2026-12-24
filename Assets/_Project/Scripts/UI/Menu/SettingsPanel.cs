using Novent.Core;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class SettingsPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new SettingsPresenter(text, this, Services.Get<UiSettings>());
        }
    }
}
