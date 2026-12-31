using Novent.Core.Requests;
using Novent.Core;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Trade
{
    public sealed class TradeReportPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new TradeReportPresenter(text, this, Services.Get<ITrade>(), Services.Get<IStorage>(),
                Services.Get<IRequestChannel>());
        }
    }
}
