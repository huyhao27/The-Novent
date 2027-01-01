using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A tool fired once. Published on the shooter's machine: recoil, sound, flash.</summary>
    public readonly struct ToolFiredEvent
    {
        public ToolFiredEvent(PlayerId player, string toolId, Vector2 origin, Vector2 direction, string hitId, bool isPracticeHit = false)
        {
            Player = player;
            ToolId = toolId;
            Origin = origin;
            Direction = direction;
            HitId = hitId;
            IsPracticeHit = isPracticeHit;
        }

        public PlayerId Player { get; }

        public string ToolId { get; }

        public Vector2 Origin { get; }

        public Vector2 Direction { get; }

        /// <summary>Null when it missed.</summary>
        public string HitId { get; }

        public bool IsPracticeHit { get; }
    }
}
