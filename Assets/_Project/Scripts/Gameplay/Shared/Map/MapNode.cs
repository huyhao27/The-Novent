using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A resource node, loose pickup or container on the map. Its loot is rolled when the map is built.</summary>
    public sealed class MapNode
    {
        public MapNode(string id, ResourceNodeDef definition, Vector2 position, float durability, IReadOnlyList<ItemAmount> loot)
        {
            Id = id;
            Definition = definition;
            Position = position;
            Durability = durability;
            Loot = loot;
        }

        public string Id { get; }

        public ResourceNodeDef Definition { get; }

        public Vector2 Position { get; }

        /// <summary>What it gives; everyone sees the same because the seed decides it.</summary>
        public IReadOnlyList<ItemAmount> Loot { get; }

        public float Durability { get; set; }

        /// <summary>Taken, opened or broken this trip.</summary>
        public bool IsDone { get; set; }

        /// <summary>Loot of this node still floating beside it.</summary>
        public List<NodeLeftover> Leftovers { get; } = new();
    }

    /// <summary>One stack a node dropped. Quantity 0 once picked up.</summary>
    public sealed class NodeLeftover
    {
        public NodeLeftover(ItemAmount item, Vector2 position)
        {
            Item = item;
            Position = position;
        }

        public ItemAmount Item { get; set; }

        public Vector2 Position { get; set; }
    }
}
