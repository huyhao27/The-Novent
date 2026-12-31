using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Visuals;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>
    /// INetSession over a running NetworkManager. Player ids are NGO client ids wrapped in PlayerId,
    /// so the host is always PlayerId(0) like in OfflineSession.
    /// </summary>
    public sealed class NgoSession : INetSession, IPlayerProfiles, ICharacterAssignments, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly List<PlayerId> _players = new();

        private readonly Dictionary<ulong, string> _profiles;
        private readonly Dictionary<ulong, byte> _characters;

        public NgoSession(NetworkManager network, int worldSeed, Dictionary<ulong, string> profiles = null,
            Dictionary<ulong, byte> characters = null)
        {
            _network = network ?? throw new ArgumentNullException(nameof(network));
            WorldSeed = worldSeed;
            _profiles = profiles;
            _characters = characters;
            _network.OnConnectionEvent += HandleConnectionEvent;
            if (_network.IsServer)
            {
                foreach (var clientId in _network.ConnectedClientsIds)
                {
                    Add(new PlayerId(clientId));
                }
            }
        }

        public bool IsHost => _network.IsServer;

        public PlayerId LocalPlayer => new(_network.LocalClientId);

        public IReadOnlyList<PlayerId> Players => _players;

        public int WorldSeed { get; }

        public string ProfileOf(PlayerId player)
        {
            return _profiles != null && _profiles.TryGetValue(player.Value, out var profile) ? profile : player.ToString();
        }

        public bool TryGetCharacter(PlayerId player, out string id)
        {
            if (_characters != null && _characters.TryGetValue(player.Value, out var index))
            {
                id = CharacterRoster.At(index);
                return true;
            }
            id = null;
            return false;
        }

        public event Action<PlayerId> PlayerJoined;

        public event Action<PlayerId> PlayerLeft;

        /// <summary>Client side: the peers the host listed when this client connected.</summary>
        public void AddKnownPlayers(IEnumerable<ulong> clientIds)
        {
            foreach (var clientId in clientIds)
            {
                Add(new PlayerId(clientId));
            }
        }

        public void Dispose()
        {
            _network.OnConnectionEvent -= HandleConnectionEvent;
        }

        private void HandleConnectionEvent(NetworkManager network, ConnectionEventData data)
        {
            switch (data.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    // On the host this is a new client; on a client it is only ever ourselves.
                    Add(new PlayerId(data.ClientId));
                    break;
                case ConnectionEvent.PeerConnected:
                    Add(new PlayerId(data.ClientId));
                    break;
                case ConnectionEvent.ClientDisconnected:
                case ConnectionEvent.PeerDisconnected:
                    Remove(new PlayerId(data.ClientId));
                    break;
            }
        }

        private void Add(PlayerId player)
        {
            if (_players.Contains(player))
            {
                return;
            }
            _players.Add(player);
            PlayerJoined?.Invoke(player);
        }

        private void Remove(PlayerId player)
        {
            if (_players.Remove(player))
            {
                PlayerLeft?.Invoke(player);
            }
            _profiles?.Remove(player.Value);
            _characters?.Remove(player.Value);
        }
    }
}
