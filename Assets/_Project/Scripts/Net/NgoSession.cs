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
    public sealed class NgoSession : INetSession, ISeats, IPlayerProfiles, ICharacterAssignments, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly List<PlayerId> _players = new();

        private readonly Dictionary<ulong, string> _profiles;
        private readonly Dictionary<ulong, byte> _characters;

        private readonly Dictionary<ulong, (PlayerId Id, int Seat)> _members;

        /// <param name="members">Connection to player and seat, filled by the host and sent to clients.
        /// Null = the connection id is the player.</param>
        public NgoSession(NetworkManager network, int worldSeed, Dictionary<ulong, string> profiles = null,
            Dictionary<ulong, byte> characters = null, Dictionary<ulong, (PlayerId Id, int Seat)> members = null)
        {
            _members = members;
            _network = network ?? throw new ArgumentNullException(nameof(network));
            WorldSeed = worldSeed;
            _profiles = profiles;
            _characters = characters;
            _network.OnConnectionEvent += HandleConnectionEvent;
            if (_network.IsServer)
            {
                foreach (var clientId in _network.ConnectedClientsIds)
                {
                    Add(clientId);
                }
            }
        }

        public bool IsHost => _network.IsServer;

        public PlayerId LocalPlayer => PlayerOf(_network.LocalClientId);

        public PlayerId PlayerOf(ulong clientId)
        {
            return _members != null && _members.TryGetValue(clientId, out var member) ? member.Id : new PlayerId(clientId);
        }

        public int SeatOf(PlayerId player)
        {
            return _members != null && _members.TryGetValue(ClientOf(player), out var member) ? member.Seat : 0;
        }

        private ulong ClientOf(PlayerId player)
        {
            if (_members != null)
            {
                foreach (var pair in _members)
                {
                    if (pair.Value.Id == player)
                    {
                        return pair.Key;
                    }
                }
            }
            return player.Value;
        }

        public IReadOnlyList<PlayerId> Players => _players;

        public IEnumerable<PlayerId> ApprovedPlayers
        {
            get
            {
                if (_members == null)
                {
                    foreach (var player in _players)
                    {
                        yield return player;
                    }
                    yield break;
                }
                foreach (var member in _members.Values)
                {
                    yield return member.Id;
                }
            }
        }

        public int WorldSeed { get; }

        public string ProfileOf(PlayerId player)
        {
            return _profiles != null && _profiles.TryGetValue(ClientOf(player), out var profile) ? profile : player.ToString();
        }

        public bool TryGetCharacter(PlayerId player, out string id)
        {
            if (_characters != null && _characters.TryGetValue(ClientOf(player), out var index))
            {
                id = CharacterRoster.At(index);
                return true;
            }
            id = null;
            return false;
        }

        public event Action<PlayerId> PlayerJoined;

        public event Action<PlayerId> PlayerLeft;

        private PlayerId? _voluntaryDeparture;

        public bool IsLeavingVoluntarily(PlayerId player) => _voluntaryDeparture == player;

        /// <summary>Client side: the peers the host listed when this client connected.</summary>
        /// <summary>Host: the same player is back on a new connection, so the old one is gone already.</summary>
        public void Drop(ulong clientId, bool isVoluntary = false) => Remove(clientId, isVoluntary);

        public void AddKnownPlayers(IEnumerable<ulong> clientIds)
        {
            foreach (var clientId in clientIds)
            {
                Add(clientId);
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
                    Add(data.ClientId);
                    break;
                case ConnectionEvent.PeerConnected:
                    Add(data.ClientId);
                    break;
                case ConnectionEvent.ClientDisconnected:
                case ConnectionEvent.PeerDisconnected:
                    Remove(data.ClientId);
                    break;
            }
        }

        private void Add(ulong clientId)
        {
            // A peer the host has not described yet comes with the next session data.
            if (_members != null && !_members.ContainsKey(clientId))
            {
                return;
            }
            var player = PlayerOf(clientId);
            if (_players.Contains(player))
            {
                return;
            }
            _players.Add(player);
            PlayerJoined?.Invoke(player);
        }

        private void Remove(ulong clientId, bool isVoluntary = false)
        {
            // Dropped before: its number could now pass for another player's id.
            if (_members != null && !_members.ContainsKey(clientId))
            {
                return;
            }

            var player = PlayerOf(clientId);
            if (_players.Remove(player))
            {
                _voluntaryDeparture = isVoluntary ? player : null;
                try
                {
                    PlayerLeft?.Invoke(player);
                }
                finally
                {
                    _voluntaryDeparture = null;
                }
            }
            _profiles?.Remove(clientId);
            _characters?.Remove(clientId);
            _members?.Remove(clientId);
        }
    }
}
