using System;
using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class CrewSession : INetSession
    {
        private readonly List<PlayerId> _players = new() { PlayerId.Local };

        public bool IsHost { get; set; } = true;
        public PlayerId LocalPlayer => PlayerId.Local;
        public IReadOnlyList<PlayerId> Players => _players;
        public int WorldSeed => 1;

        public event Action<PlayerId> PlayerJoined { add { } remove { } }
        public event Action<PlayerId> PlayerLeft { add { } remove { } }

        public PlayerId Join(ulong id)
        {
            var player = new PlayerId(id);
            _players.Add(player);
            return player;
        }
    }
}
