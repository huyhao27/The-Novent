using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Over a ship that asks for a repair: the offer, then the work done on it.</summary>
    public sealed class ServiceCard
    {
        private readonly IWorldLabel _text;
        private readonly IWorldBar _progress;
        private readonly string _offered;
        private readonly string _accepted;

        public ServiceCard(PortKit kit, Vector2 berth)
        {
            var settings = kit.Settings;
            _text = kit.CreateLabel(berth, settings.ServiceNameHeight);
            _text.SetColor(settings.Warning);
            _progress = kit.CreateBar(berth, settings.ServiceBarHeight, settings.PatienceBarSize);
            _progress.SetColor(settings.Progress);
            _offered = kit.Texts.Get("tradeviews.service.offered");
            _accepted = kit.Texts.Get("tradeviews.service.accepted");
        }

        /// <param name="service">Null or finished hides the card.</param>
        public void Refresh(ITradeService service)
        {
            var isAccepted = service != null && service.State == ServiceState.Accepted;
            var isOffered = service != null && service.State == ServiceState.Offered;
            _text.SetVisible(isAccepted || isOffered);
            _progress.SetVisible(isAccepted);
            if (isAccepted)
            {
                _text.SetText(_accepted);
                _progress.SetValue(service.Progress);
            }
            else if (isOffered)
            {
                _text.SetText(_offered);
            }
        }
    }
}
