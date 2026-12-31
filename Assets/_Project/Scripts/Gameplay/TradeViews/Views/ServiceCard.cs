using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Over a ship that asks for something: the offer, then how it is done or that it went wrong.</summary>
    public sealed class ServiceCard
    {
        private readonly PortKit _kit;
        private readonly IWorldLabel _text;
        private readonly IWorldBar _patience;
        private readonly IWorldBar _progress;
        private string _key;

        public ServiceCard(PortKit kit, Vector2 berth)
        {
            _kit = kit;
            var settings = kit.Settings;
            _text = kit.CreateLabel(berth, settings.ServiceNameHeight);
            _patience = kit.CreateBar(PortPlacement.Beside(berth, settings.PatienceBarAt.y), settings.PatienceBarAt.x,
                settings.PatienceBarSize);
            _progress = kit.CreateBar(berth, settings.ServiceBarHeight, settings.PatienceBarSize);
            _progress.SetColor(settings.Progress);
        }

        public void Refresh(ITradeShip ship)
        {
            var service = ship?.Service;
            var isAccepted = service != null && service.State == ServiceState.Accepted;
            var isShown = isAccepted || (service != null && service.State == ServiceState.Offered);
            _text.SetVisible(isShown);
            var patience = TradeCardReadings.ServicePatience(ship);
            _patience.SetVisible(patience.HasValue);
            if (patience.HasValue)
            {
                _patience.SetValue(patience.Value);
                _patience.SetColor(_kit.Settings.PatienceColor(patience.Value));
            }
            // The other two kinds show how far they are where they are done.
            var hasBar = isAccepted && service.Kind == ServiceKind.Hull;
            _progress.SetVisible(hasBar);
            if (hasBar)
            {
                _progress.SetValue(service.Progress);
            }
            if (!isShown)
            {
                return;
            }
            var key = PortReadings.ServiceTextKey(service);
            if (key != _key)
            {
                _key = key;
                _text.SetText(_kit.Texts.Get(key));
                _text.SetColor(service.IsPaused ? _kit.Settings.Danger : _kit.Settings.Warning);
            }
        }
    }
}
