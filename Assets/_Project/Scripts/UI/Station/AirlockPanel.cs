using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Menu;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class AirlockPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new AirlockPresenter(
                text,
                this,
                Services.Get<IEquipment>(),
                Services.Get<IStorage>(),
                Services.Get<IDayCycle>(),
                Services.Get<IExpedition>(),
                Services.Get<IRequestChannel>(),
                LocalPlayer,
                () => Services.TryGet(out UiSettings settings) && settings.IsNiamh);
        }
    }
}
