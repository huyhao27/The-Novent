using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Trade
{
    public sealed class TradeMenuPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new TradeMenuPresenter(
                text,
                this,
                Services.Get<ITrade>(),
                Services.Get<IStorage>(),
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>());
        }
    }
}
