using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A recall hold ended before reaching completion.</summary>
    public readonly struct RecallCancelledEvent
    {
        public RecallCancelledEvent(PlayerId player, Vector2 position)
        {
            Player = player;
            Position = position;
        }

        public PlayerId Player { get; }

        public Vector2 Position { get; }
    }
}
