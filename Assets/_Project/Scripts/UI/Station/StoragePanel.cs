using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class StoragePanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new StoragePresenter(text, this, Services.Get<IStorage>(), Services.Get<IContentDatabase>());
        }
    }
}
