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
        private readonly NumberLabel _seconds;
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
            _seconds = new NumberLabel(
                kit.CreateLabel(PortPlacement.Beside(berth, settings.PatienceTextAt.y), settings.PatienceTextAt.x), kit.Texts);
        }

        /// <param name="patience">Seconds left; 0 with patienceMax 0 hides the clock.</param>
        public void Show(string productKey, float patience, float patienceMax)
        {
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

            var hasClock = patienceMax > 0f;
            _patience.SetVisible(hasClock);
            if (!hasClock)
            {
                _seconds.Hide();
                return;
            }
            var share = patience / patienceMax;
            var color = _kit.Settings.PatienceColor(share);
            _patience.SetValue(share);
            _patience.SetColor(color);
            _seconds.Show("tradeviews.seconds", Mathf.CeilToInt(patience));
            _seconds.SetColor(color);
        }

        public void Hide()
        {
            Show(null, 0f, 0f);
        }
    }
}
