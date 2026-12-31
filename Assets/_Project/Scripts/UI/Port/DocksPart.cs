using System;
using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>One card per dock.</summary>
    public sealed class DocksPart : PortPart
    {
        [SerializeField] private DockCard[] _cards = Array.Empty<DockCard>();

        private int _servicePay;
        private RectTransform _area;

        protected override void OnBegin()
        {
            base.OnBegin();
            _area = (RectTransform)transform;
            _servicePay = (int)Services.Get<IContentDatabase>().Number("RewardProfile", "c1", "ServiceBaseReward");
            foreach (var card in _cards)
            {
                card.Forget();
                card.PlaceIn(_area);
            }
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                var dock = i < session.Docks.Count ? session.Docks[i] : null;
                var point = Vector2.zero;
                var isShown = PortReader.HasDockCard(dock?.Ship) && Trade.Layout != null
                    && ScreenAnchor.TryProject(_area, Trade.Layout.Dock(i), 0f, out point);
                SetActive(_cards[i], isShown);
                if (isShown)
                {
                    _cards[i].Show(dock, Text, _servicePay);
                    _cards[i].Place(_area.rect, point, dock.Index);
                }
            }
        }
    }
}
