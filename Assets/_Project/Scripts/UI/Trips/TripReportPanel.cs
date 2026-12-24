using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.UI.Screens;

namespace Novent.UI.Trips
{
    public sealed class TripReportPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new TripReportPresenter(
                text, this, Services.Get<IExpedition>(), Services.Get<IContentDatabase>(), Services.Get<IRequestChannel>());
        }
    }
}
