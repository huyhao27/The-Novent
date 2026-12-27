using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A creature's rush ended against something solid; it is stunned for a moment. Published on the host.</summary>
    public readonly struct CreatureBumpedEvent
    {
        public CreatureBumpedEvent(string creatureId, string speciesId, Vector2 position, Vector2 direction)
        {
            CreatureId = creatureId;
            SpeciesId = speciesId;
            Position = position;
            Direction = direction;
        }

        public string CreatureId { get; }

        public string SpeciesId { get; }

        /// <summary>Where its body touches what it hit.</summary>
        public Vector2 Position { get; }

        /// <summary>Unit direction of the rush.</summary>
        public Vector2 Direction { get; }
    }
}
