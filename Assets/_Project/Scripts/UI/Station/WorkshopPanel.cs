using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Workshop;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class WorkshopPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new WorkshopPresenter(
                text,
                this,
                Services.Get<IWorkshop>(),
                Services.Get<IEquipment>(),
                Services.Get<IStorage>(),
                Services.Get<IMaterialPlanner>(),
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>());
        }
    }
}
