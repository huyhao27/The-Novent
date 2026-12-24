using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct CreatureHitEvent
    {
        public CreatureHitEvent(string creatureId, float amount, Vector2 position)
        {
            CreatureId = creatureId;
            Amount = amount;
            Position = position;
        }

        public string CreatureId { get; }

        public float Amount { get; }

        public Vector2 Position { get; }
    }
}
