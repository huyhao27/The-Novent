using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Takes the crew back to the station when the trading hour closes.</summary>
    public sealed class PortFlow : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus<TradeEndedEvent>.Subscribe(HandleTradeEnded);
        }

        private void OnDisable()
        {
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            // Clients follow the host's scene.
            if (Services.Get<INetSession>().IsHost)
            {
                Services.Get<ISceneFlow>().GoTo(GameScene.Station);
            }
        }
    }
}
