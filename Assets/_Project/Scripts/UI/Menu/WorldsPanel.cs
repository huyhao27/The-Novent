using Novent.Core;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class WorldsPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new WorldsPresenter(text, this, Services.Get<IWorldLibrary>(), Services.Get<WorldStarter>());
        }
    }
}
