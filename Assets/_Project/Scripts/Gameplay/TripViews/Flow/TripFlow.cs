using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Takes the crew out when a trip starts and back when it ends. Acts only from the scene the crew is
    /// expected in, so tests and dev scenes may run a trip anywhere.
    /// </summary>
    public sealed class TripFlow : IDisposable
    {
        private readonly ISceneFlow _scenes;
        private readonly Func<INetSession> _session;

        private readonly Action<bool, Action> _cut;

        /// <param name="cut">Plays the way out (true) or home around the scene change; null changes at once.</param>
        public TripFlow(ISceneFlow scenes, Func<INetSession> session, Action<bool, Action> cut = null)
        {
            _cut = cut ?? ((_, swap) => swap());
            _scenes = scenes;
            _session = session;
            EventBus<TripStartedEvent>.Subscribe(HandleStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleEnded);
        }

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleEnded);
        }

        private void HandleStarted(TripStartedEvent e)
        {
            if (_scenes.Current == GameScene.Station)
            {
                _cut(true, () => Move(GameScene.Station, GameScene.Expedition));
            }
        }

        private void HandleEnded(TripEndedEvent e)
        {
            if (_scenes.Current != GameScene.Expedition)
            {
                return;
            }
            // As on the web: only flying home is cut, not a beacon, fainting or quitting.
            if (e.Result.Outcome == TripOutcome.Returned && !e.Result.ByBeacon)
            {
                _cut(false, () => Move(GameScene.Expedition, GameScene.Station));
                return;
            }
            Move(GameScene.Expedition, GameScene.Station);
        }

        private void Move(GameScene from, GameScene to)
        {
            // Clients follow the host's scene.
            if (_scenes.Current == from && _session().IsHost)
            {
                _scenes.GoTo(to);
            }
        }
    }
}
