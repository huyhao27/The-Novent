using System;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class SleepPresenter : ScreenPresenter
    {
        private readonly IDayCycle _day;
        private readonly ITrade _trade;
        private readonly ITradePreparation _preparation;
        private readonly Action _slept;
        private readonly Action _skipped;

        /// <param name="slept">Goes to bed. Runs after the screen has closed, so it cannot be pressed twice.</param>
        /// <param name="skipped">Skips the rest of this phase, likewise.</param>
        public SleepPresenter(UiText text, IScreenHost host, IDayCycle day, ITrade trade, Action slept, Action skipped,
            ITradePreparation preparation)
            : base(text, host)
        {
            _day = day;
            _trade = trade;
            _preparation = preparation;
            _slept = slept;
            _skipped = skipped;
        }

        public override ScreenModel Build()
        {
            var sleep = _day.CheckSleep();
            var skip = _day.CheckSkip();
            var isCrewSleep = _day.Phase == DayPhase.Sleep && _preparation.IsCoop;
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
                    Text = Text.Get(isCrewSleep && _preparation.IsReadyToSleep ? "ui.trade-menu.cancel-ready"
                        : isCrewSleep ? "ui.trade-menu.ready" : "ui.sleep.sleep"),
                    IsEnabled = sleep.IsOk,
                    Reason = Text.Reason(sleep),
                    Pressed = () => CloseAnd(_slept)
                }
            };
            if (!sleep.IsOk && skip.IsOk)
            {
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.sleep.skip"), Pressed = () => CloseAnd(_skipped)
                };
            }
            return model;
        }

        private void CloseAnd(Action chosen)
        {
            Host.Close();
            chosen();
        }
    }
}
