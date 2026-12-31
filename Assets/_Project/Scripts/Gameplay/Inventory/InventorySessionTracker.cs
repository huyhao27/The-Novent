using System;
using Novent.Core.Session;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Tracks the active INetSession for inventory services, clearing state on session changes,
    /// initializing host player entries, and removing entries when players leave on either host or client.
    /// </summary>
    internal sealed class InventorySessionTracker : IDisposable
    {
        private readonly Func<INetSession> _sessionProvider;
        private readonly Action<INetSession> _onSessionReset;
        private readonly Action<PlayerId> _onHostPlayerJoined;
        private readonly Action<PlayerId> _onPlayerLeft;
        private INetSession _currentSession;

        public InventorySessionTracker(
            Func<INetSession> sessionProvider,
            Action<INetSession> onSessionReset,
            Action<PlayerId> onHostPlayerJoined,
            Action<PlayerId> onPlayerLeft)
        {
            _sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
            _onSessionReset = onSessionReset ?? throw new ArgumentNullException(nameof(onSessionReset));
            _onHostPlayerJoined = onHostPlayerJoined ?? throw new ArgumentNullException(nameof(onHostPlayerJoined));
            _onPlayerLeft = onPlayerLeft ?? throw new ArgumentNullException(nameof(onPlayerLeft));
        }

        public INetSession Sync()
        {
            var session = _sessionProvider();
            if (ReferenceEquals(session, _currentSession))
            {
                return _currentSession;
            }

            if (_currentSession != null)
            {
                _currentSession.PlayerJoined -= HandlePlayerJoined;
                _currentSession.PlayerLeft -= HandlePlayerLeft;
            }

            _currentSession = session;
            _onSessionReset(_currentSession);

            if (_currentSession != null)
            {
                _currentSession.PlayerJoined += HandlePlayerJoined;
                _currentSession.PlayerLeft += HandlePlayerLeft;
                if (_currentSession.IsHost)
                {
                    _onHostPlayerJoined(_currentSession.LocalPlayer);
                    var players = _currentSession.Players;
                    if (players != null)
                    {
                        for (var i = 0; i < players.Count; i++)
                        {
                            _onHostPlayerJoined(players[i]);
                        }
                    }
                }
            }

            return _currentSession;
        }

        public void Dispose()
        {
            if (_currentSession != null)
            {
                _currentSession.PlayerJoined -= HandlePlayerJoined;
                _currentSession.PlayerLeft -= HandlePlayerLeft;
                _currentSession = null;
            }
        }

        private void HandlePlayerJoined(PlayerId player)
        {
            var session = Sync();
            if (session == null || !session.IsHost)
            {
                return;
            }
            _onHostPlayerJoined(player);
        }

        private void HandlePlayerLeft(PlayerId player)
        {
            var session = Sync();
            if (session == null)
            {
                return;
            }
            _onPlayerLeft(player);
        }
    }
}
