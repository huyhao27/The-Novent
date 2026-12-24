using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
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

        public TripFlow(ISceneFlow scenes, Func<INetSession> session)
        {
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
            Move(GameScene.Station, GameScene.Expedition);
        }

        private void HandleEnded(TripEndedEvent e)
        {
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
