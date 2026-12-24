using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>What the crew still has to collect, most urgent first, and what an item is worth because of it.</summary>
    internal sealed class Shopping
    {
        // Shop price per unit where there is one: how the design itself values a raw material.
        private static readonly Dictionary<string, float> s_worth = new()
        {
            { "RES-101", 15f }, { "RES-102", 15f }, { "RES-103", 40f }, { "RES-104", 60f }, { "RES-105", 25f }, { "RES-106", 65f }
        };

        private readonly IContentDatabase _content;
        private readonly Dictionary<string, float> _missing = new();

        public Shopping(IContentDatabase content)
        {
            _content = content;
        }

        public void SetMissing(IReadOnlyDictionary<string, int> missing)
        {
            _missing.Clear();
            foreach (var pair in missing)
            {
                _missing[pair.Key] = pair.Value;
            }
        }

        public bool IsMissing(string itemId, int inCargo)
        {
            return _missing.TryGetValue(itemId, out var count) && count > inCargo;
        }

        public float Worth(string itemId, int inCargo)
        {
            s_worth.TryGetValue(itemId, out var worth);
            return IsMissing(itemId, inCargo) ? worth * 3f : worth * 0.6f;
        }

        /// <summary>What a player can expect from a kind of node; what is really inside is not known.</summary>
        public float Expect(ResourceNodeDef node, System.Func<string, int> inCargo)
        {
            var total = 0f;
            foreach (var group in _content.LootTables.Get(node.LootTableId).Groups)
            {
                var weights = 0f;
                var worth = 0f;
                foreach (var entry in group.Entries)
                {
                    weights += entry.Weight;
                    worth += entry.Weight * (entry.MinQuantity + entry.MaxQuantity) / 2f * Worth(entry.ItemId, inCargo(entry.ItemId));
                }
                total += worth / weights * group.MinRolls;
            }
            return total;
        }
    }
}
