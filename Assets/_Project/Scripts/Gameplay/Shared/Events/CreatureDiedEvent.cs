using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A creature was killed and left a dead specimen. Published on every machine.</summary>
    public readonly struct CreatureDiedEvent
    {
        public CreatureDiedEvent(string creatureId, Specimen remains, Vector2 position)
        {
            CreatureId = creatureId;
            Remains = remains;
            Position = position;
        }

        public string CreatureId { get; }

        public Specimen Remains { get; }

        public Vector2 Position { get; }
    }
}
