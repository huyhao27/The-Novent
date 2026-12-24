using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class SleepPresenter : ScreenPresenter
    {
        private readonly IDayCycle _day;
        private readonly ITrade _trade;
        private readonly IRequestChannel _requests;

        public SleepPresenter(UiText text, IScreenHost host, IDayCycle day, ITrade trade, IRequestChannel requests)
            : base(text, host)
        {
            _day = day;
            _trade = trade;
            _requests = requests;
        }

        public override ScreenModel Build()
        {
            var sleep = _day.CheckSleep();
            var skip = _day.CheckSkip();
            var model = new ScreenModel
            {
                Title = Text.Get("ui.sleep.title"),
                PictureId = "evening/sleep",
                DetailTitle = Text.Get("ui.sleep.days", _day.Day, _day.Day + 1),
                DetailBody = Text.Get("ui.sleep.now", Text.Get("daycycle.phase." + _day.Phase)),
                // Said out loud because a missed trading hour cannot be bought back.
                Note = _trade.CheckOpen().IsOk ? Text.Get("ui.sleep.no-trade-yet") : null,
                Primary = new ActionModel
                {
                    Text = Text.Get("ui.sleep.sleep"),
                    IsEnabled = sleep.IsOk,
                    Reason = Text.Reason(sleep),
                    Pressed = () => SendAndClose(new SleepRequest())
                }
            };
            if (!sleep.IsOk && skip.IsOk)
            {
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.sleep.skip"), Pressed = () => SendAndClose(new SkipPhaseRequest())
                };
            }
            return model;
        }

        private void SendAndClose<T>(T request) where T : struct
        {
            _requests.Send(request);
            Host.Close();
        }
    }
}
