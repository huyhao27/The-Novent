using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class CreditsPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new CreditsPresenter(text, this);
        }
    }
}
