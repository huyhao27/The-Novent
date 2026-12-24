using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class NotebookPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new NotebookPresenter(
                text,
                this,
                Services.Get<IStory>(),
                Services.Get<IStation>(),
                Services.Get<IStorage>(),
                Services.Get<IContentDatabase>());
        }
    }
}
