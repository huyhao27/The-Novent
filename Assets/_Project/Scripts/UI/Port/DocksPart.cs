using System;
using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>One card per dock.</summary>
    public sealed class DocksPart : PortPart
    {
        [SerializeField] private DockCard[] _cards = Array.Empty<DockCard>();

        private int _servicePay;

        protected override void OnBegin()
        {
            base.OnBegin();
            _servicePay = (int)Services.Get<IContentDatabase>().Number("RewardProfile", "c1", "ServiceBaseReward");
            foreach (var card in _cards)
            {
                card.Forget();
            }
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                // A free dock has nothing to say.
                var isShown = i < session.Docks.Count && (session.Docks[i].Ship != null || TradeCardReadings.DockTextKey(session.Docks[i]) != null);
                SetActive(_cards[i], isShown);
                if (isShown)
                {
                    _cards[i].Show(session.Docks[i], Text, _servicePay);
                }
            }
        }
    }
}
