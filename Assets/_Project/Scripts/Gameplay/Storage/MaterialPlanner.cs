using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Storage
{
    /// <summary>
    /// Plans against a copy of storage, so a plan never changes anything. Missing components are
    /// refined from what is left after the direct inputs already planned.
    /// </summary>
    public sealed class MaterialPlanner : IMaterialPlanner
    {
        private readonly IStorage _storage;
        private readonly Dictionary<string, RecipeDef> _refining = new();

        public MaterialPlanner(IContentDatabase content, IStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            foreach (var recipe in content.Recipes.All)
            {
                if (recipe.OutputId != null && recipe.Use is "Refine" or "Craft")
                {
                    _refining[recipe.OutputId] = recipe;
                }
            }
        }

        public MaterialPlan Plan(IReadOnlyList<ItemAmount> inputs, int count, bool canRefineMissing)
        {
            var draft = new Draft(_storage, canRefineMissing ? _refining : null);
            for (var i = 0; i < inputs.Count; i++)
            {
                draft.Take(inputs[i].ItemId, inputs[i].Quantity * count);
            }
            return new MaterialPlan(draft.Taken, draft.Refined, draft.Missing);
        }

        private sealed class Draft
        {
            private readonly IStorage _storage;
            private readonly Dictionary<string, RecipeDef> _refining;

            public Draft(IStorage storage, Dictionary<string, RecipeDef> refining)
            {
                _storage = storage;
                _refining = refining;
            }

            public List<ItemAmount> Taken { get; } = new();

            public List<ItemAmount> Refined { get; } = new();

            public List<ItemAmount> Missing { get; } = new();

            public void Take(string itemId, int quantity)
            {
                var fromStorage = Math.Min(_storage.Count(itemId) - QuantityOf(Taken, itemId), quantity);
                if (fromStorage > 0)
                {
                    Add(Taken, itemId, fromStorage);
                    quantity -= fromStorage;
                }
                if (quantity == 0)
                {
                    return;
                }
                if (_refining == null || !_refining.TryGetValue(itemId, out var recipe))
                {
                    Add(Missing, itemId, quantity);
                    return;
                }
                for (var i = 0; i < recipe.Inputs.Count; i++)
                {
                    Take(recipe.Inputs[i].ItemId, recipe.Inputs[i].Quantity * quantity);
                }
                Add(Refined, itemId, quantity);
            }

            private static int QuantityOf(List<ItemAmount> list, string itemId)
            {
                var index = list.FindIndex(item => item.ItemId == itemId);
                return index < 0 ? 0 : list[index].Quantity;
            }

            private static void Add(List<ItemAmount> list, string itemId, int quantity)
            {
                var index = list.FindIndex(item => item.ItemId == itemId);
                if (index < 0)
                {
                    list.Add(new ItemAmount(itemId, quantity));
                    return;
                }
                list[index] = new ItemAmount(itemId, list[index].Quantity + quantity);
            }
        }
    }
}
