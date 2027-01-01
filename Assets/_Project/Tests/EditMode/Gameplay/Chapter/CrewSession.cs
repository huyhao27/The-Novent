using System;
using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class CrewSession : INetSession, IPlayerProfiles
    {
        private readonly List<PlayerId> _players = new() { PlayerId.Local };

        public bool IsHost { get; set; } = true;
        public PlayerId LocalPlayer { get; set; } = PlayerId.Local;
        public IReadOnlyList<PlayerId> Players => _players;
        public int WorldSeed => 1;

        public event Action<PlayerId> PlayerJoined;
        public event Action<PlayerId> PlayerLeft;

        private readonly Dictionary<PlayerId, string> _profiles = new();

        public string ProfileOf(PlayerId player)
        {
            return _profiles.TryGetValue(player, out var profile) ? profile : player.ToString();
        }

        public void Leave(PlayerId player)
        {
            _players.Remove(player);
            PlayerLeft?.Invoke(player);
            _profiles.Remove(player);
        }

        public PlayerId Join(ulong id, string profile = null)
        {
            var player = new PlayerId(id);
            _players.Add(player);
            if (profile != null)
            {
                _profiles[player] = profile;
            }
            PlayerJoined?.Invoke(player);
            return player;
        }
    }
}
