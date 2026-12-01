using System;

namespace Novent.Core.Session
{
    /// <summary>What the host decides when opening a room.</summary>
    public readonly struct HostOptions
    {
        /// <summary>GDD: co-op 1–4 players.</summary>
        public const int MaxPlayersLimit = 4;

        public HostOptions(int worldSeed, int maxPlayers = MaxPlayersLimit)
        {
            WorldSeed = worldSeed;
            MaxPlayers = Math.Clamp(maxPlayers, 1, MaxPlayersLimit);
        }

        /// <summary>Seed stored in the world save; every client receives it through INetSession.WorldSeed.</summary>
        public int WorldSeed { get; }

        /// <summary>Including the host, clamped to 1..MaxPlayersLimit.</summary>
        public int MaxPlayers { get; }
    }
}
