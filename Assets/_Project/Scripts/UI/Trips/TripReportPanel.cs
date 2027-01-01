using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.UI.Screens;

namespace Novent.UI.Trips
{
    public sealed class TripReportPanel : ScreenPanel
    {
        protected override void OnOpened()
        {
            base.OnOpened();
            EventBus<TripReportChangedEvent>.Subscribe(HandleReportChanged);
        }

        protected override void OnClosed()
        {
            EventBus<TripReportChangedEvent>.Unsubscribe(HandleReportChanged);
            base.OnClosed();
        }

        protected override void OnDestroy()
        {
            EventBus<TripReportChangedEvent>.Unsubscribe(HandleReportChanged);
            base.OnDestroy();
        }

        private void HandleReportChanged(TripReportChangedEvent e) => ((IScreenHost)this).Refresh();

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new TripReportPresenter(
                text, this, Services.Get<IExpedition>(), Services.Get<IContentDatabase>(), Services.Get<IRequestChannel>());
        }
    }
}
