using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A group of one species placed on the map.</summary>
    public sealed class CreatureSite
    {
        public CreatureSite(string id, string speciesId, Vector2 position, int count)
        {
            Id = id;
            SpeciesId = speciesId;
            Position = position;
            Count = count;
        }

        public string Id { get; }

        public string SpeciesId { get; }

        public Vector2 Position { get; }

        /// <summary>Animals in the group; 0 = roll from the species' group size.</summary>
        public int Count { get; }

        /// <summary>Animals of this group already caught or killed today.</summary>
        public int Lost { get; set; }
    }
}
