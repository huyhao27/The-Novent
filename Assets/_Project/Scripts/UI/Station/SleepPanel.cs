using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class SleepPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new SleepPresenter(
                text,
                this,
                Services.Get<IDayCycle>(),
                Services.Get<ITrade>(),
                () => Panels.Open<DayCardPanel>(night => night.Sleep()),
                SkipPhase);
        }

        private void SkipPhase()
        {
            var from = Services.Get<IDayCycle>().Phase;
            Services.Get<IRequestChannel>().Send(new SkipPhaseRequest());
            // Not read back from the game: a guest's answer comes later than the banner.
            Panels.Open<PhaseBannerPanel>(banner => banner.Show(from, from + 1));
        }
    }
}
