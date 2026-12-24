using Novent.Core.Session;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A creature was taken alive. Published on every machine; the specimen goes to that player.</summary>
    public readonly struct CreatureCapturedEvent
    {
        public CreatureCapturedEvent(PlayerId player, string creatureId, Specimen specimen, Vector2 position)
        {
            Player = player;
            CreatureId = creatureId;
            Specimen = specimen;
            Position = position;
        }

        public PlayerId Player { get; }

        public string CreatureId { get; }

        public Specimen Specimen { get; }

        public Vector2 Position { get; }
    }
}
