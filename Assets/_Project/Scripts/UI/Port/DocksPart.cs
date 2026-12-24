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
                SetActive(_cards[i], i < session.Docks.Count);
                if (i < session.Docks.Count)
                {
                    _cards[i].Show(session.Docks[i], Text, _servicePay);
                }
            }
        }
    }
}
