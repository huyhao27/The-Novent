using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class HowToPlayPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new HowToPlayPresenter(text, this);
        }
    }
}
