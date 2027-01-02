using Novent.Core;
using Novent.Core.Requests;
using Novent.Core.Session;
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
                Sleep,
                SkipPhase,
                Services.Get<ITradePreparation>());
        }

        private void Sleep()
        {
            if (TryVoteToSkipEvening())
            {
                return;
            }
            var day = Services.Get<IDayCycle>();
            var trade = Services.Get<ITradePreparation>();
            if (day.Phase == DayPhase.Sleep && trade.IsCoop)
            {
                Services.Get<IRequestChannel>().Send(new VoteSkipEveningRequest
                {
                    Day = day.Day, IsSleep = true, IsYes = !trade.IsReadyToSleep
                });
                return;
            }
            if (Services.Get<INetSession>().IsHost)
            {
                Panels.Open<DayCardPanel>(night => night.Sleep());
            }
            else
            {
                Services.Get<IRequestChannel>().Send(new SleepRequest());
            }
        }

        private void SkipPhase()
        {
            if (TryVoteToSkipEvening())
            {
                return;
            }
            var day = Services.Get<IDayCycle>();
            var from = day.Phase;
            Services.Get<IRequestChannel>().Send(new SkipPhaseRequest { Day = day.Day, Phase = from });
            // Not read back from the game: a guest's answer comes later than the banner.
            Panels.Open<PhaseBannerPanel>(banner => banner.Show(from, from + 1));
        }

        private bool TryVoteToSkipEvening()
        {
            var day = Services.Get<IDayCycle>();
            if (day.Phase != DayPhase.Evening || !Services.TryGet<ITradePreparation>(out var trade) || !trade.IsCoop)
            {
                return false;
            }
            Services.Get<IRequestChannel>().Send(new VoteSkipEveningRequest
            {
                Day = day.Day, Revision = trade.SkipRevision, IsYes = true
            });
            Panels.Close<SleepPanel>();
            Panels.Open<EveningPanel>();
            return true;
        }
    }
}
