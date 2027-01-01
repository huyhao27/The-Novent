using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class EveningPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new EveningPresenter(
                text,
                this,
                Services.Get<IDayCycle>(),
                Services.Get<ITrade>(),
                Services.Get<IExpedition>(),
                Services.Get<IStorage>(),
                Services.Get<IStation>(), Services.Get<ITradePreparation>(), Services.Get<IRequestChannel>());
        }
    }
}
