using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class SleepPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new SleepPresenter(
                text, this, Services.Get<IDayCycle>(), Services.Get<ITrade>(), Services.Get<IRequestChannel>());
        }
    }
}
