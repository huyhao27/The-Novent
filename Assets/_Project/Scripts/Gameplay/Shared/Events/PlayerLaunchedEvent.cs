using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A player started thrusting from (near) rest — the cue for launch smoke and a thruster sound.
    /// Published on the machine simulating that player; one-shot effect, carries no synced state.
    /// </summary>
    public readonly struct PlayerLaunchedEvent
    {
        public PlayerLaunchedEvent(PlayerId player, Vector2 direction)
        {
            Player = player;
            Direction = direction;
        }

        public PlayerId Player { get; }

        /// <summary>Unit thrust direction on the flight plane (x = world X, y = world Z).</summary>
        public Vector2 Direction { get; }
    }
}
