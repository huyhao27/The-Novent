using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A tool hit a creature it cannot work on: the Tether cannot take this species, or it is immune to
    /// stasis. Published on the shooter's machine.
    /// </summary>
    public readonly struct CreatureResistedEvent
    {
        public CreatureResistedEvent(PlayerId player, string creatureId, string speciesId, string toolId, Vector2 position)
        {
            Player = player;
            CreatureId = creatureId;
            SpeciesId = speciesId;
            ToolId = toolId;
            Position = position;
        }

        public PlayerId Player { get; }

        public string CreatureId { get; }

        public string SpeciesId { get; }

        public string ToolId { get; }

        public Vector2 Position { get; }
    }
}
