using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Over a waiting ship: what it wants and how long it still waits.</summary>
    public sealed class OrderCard
    {
        private readonly PortKit _kit;
        private readonly GoodsView _goods;
        private readonly IWorldLabel _name;
        private readonly IWorldBar _patience;
        private string _key;

        public OrderCard(PortKit kit, Vector2 berth)
        {
            _kit = kit;
            var settings = kit.Settings;
            _goods = new GoodsView(kit);
            _goods.Sprite.SetScale(settings.OrderIconScale);
            PortPlacement.PlaceCard(_goods.Sprite, berth, settings.OrderIconAt);
            _name = kit.CreateLabel(berth, settings.OrderNameHeight);
            _patience = kit.CreateBar(PortPlacement.Beside(berth, settings.PatienceBarAt.y), settings.PatienceBarAt.x,
                settings.PatienceBarSize);
        }

        public void Show(ITradeOrder order)
        {
            var productKey = order?.ProductKey;
            _goods.Show(productKey);
            _name.SetVisible(productKey != null);
            if (productKey != _key)
            {
                _key = productKey;
                if (productKey != null)
                {
                    _name.SetText(_kit.Texts.Get(PortReadings.NameOf(productKey)));
                }
            }

            var patience = TradeCardReadings.OrderPatience(order);
            _patience.SetVisible(patience.HasValue);
            if (patience.HasValue)
            {
                _patience.SetValue(patience.Value);
                _patience.SetColor(_kit.Settings.PatienceColor(patience.Value));
            }
        }
    }
}
