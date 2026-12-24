using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on that player's machine.</summary>
    public readonly struct PlayerDashedEvent
    {
        public PlayerDashedEvent(PlayerId player, Vector2 direction)
        {
            Player = player;
            Direction = direction;
        }

        public PlayerId Player { get; }

        public Vector2 Direction { get; }
    }
}
