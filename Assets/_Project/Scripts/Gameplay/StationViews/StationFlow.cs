using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Takes the crew from the station to the port when a trading hour opens.</summary>
    public sealed class StationFlow : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
        }

        private void OnDisable()
        {
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
        }

        private void HandleTradeStarted(TradeStartedEvent e)
        {
            // Clients follow the host's scene.
            if (Services.Get<INetSession>().IsHost)
            {
                Services.Get<ISceneFlow>().GoTo(GameScene.Port);
            }
        }
    }
}
