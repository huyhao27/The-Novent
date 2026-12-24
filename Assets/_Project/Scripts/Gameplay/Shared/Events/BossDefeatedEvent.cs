using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Scrapmaw is down for good. Published on every machine.</summary>
    public readonly struct BossDefeatedEvent
    {
        public BossDefeatedEvent(string bossId, Vector2 position)
        {
            BossId = bossId;
            Position = position;
        }

        public string BossId { get; }

        public Vector2 Position { get; }
    }
}
