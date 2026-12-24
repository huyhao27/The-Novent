using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>One product: on the counter, in hand, in the machine or on an order.</summary>
    public sealed class GoodsView
    {
        private static readonly Vector2 s_fallbackFootprint = new(0.4f, 0.4f);

        private const float FallbackHeight = 0.3f;

        private readonly ISpriteView _sprite;
        private readonly Color _deadTint;
        private string _key;

        public GoodsView(PortKit kit)
        {
            _sprite = kit.CreateSprite(s_fallbackFootprint, FallbackHeight);
            _sprite.SetVisible(false);
            _deadTint = kit.Settings.DeadTint;
        }

        public ISpriteView Sprite => _sprite;

        /// <param name="productKey">Null hides it.</param>
        public void Show(string productKey)
        {
            if (productKey == _key)
            {
                return;
            }
            _key = productKey;
            _sprite.SetVisible(productKey != null);
            if (productKey == null)
            {
                return;
            }
            _sprite.Show(PortReadings.ProductIdOf(productKey), VisualStates.World);
            _sprite.SetTint(PortReadings.StarOf(productKey) == 0 ? _deadTint : Color.white);
        }
    }
}
