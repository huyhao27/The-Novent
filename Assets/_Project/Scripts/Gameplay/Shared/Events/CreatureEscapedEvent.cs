using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A held creature broke out of the Tether alive. Published on the machine of the player who held it.</summary>
    public readonly struct CreatureEscapedEvent
    {
        public CreatureEscapedEvent(PlayerId player, string creatureId, string speciesId, Vector2 position)
        {
            Player = player;
            CreatureId = creatureId;
            SpeciesId = speciesId;
            Position = position;
        }

        public PlayerId Player { get; }

        public string CreatureId { get; }

        public string SpeciesId { get; }

        public Vector2 Position { get; }
    }
}
