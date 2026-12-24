using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.UI.Screens
{
    /// <summary>Material rows with have/need, shared by crafting, upgrades and repairs.</summary>
    public static class MaterialLines
    {
        /// <param name="canRefine">The shortage can be made up by refining: a warning instead of a cross.</param>
        public static void Add(
            List<ItemModel> lines, UiText text, IStorage storage, IReadOnlyList<ItemAmount> inputs, int count, bool canRefine)
        {
            foreach (var input in inputs)
            {
                var need = input.Quantity * count;
                var have = storage.Count(input.ItemId);
                lines.Add(new ItemModel
                {
                    Id = input.ItemId,
                    IconId = input.ItemId,
                    Title = text.Name(input.ItemId),
                    Value = text.HaveNeed(have, need),
                    Mark = have >= need ? ItemMark.Enough : canRefine ? ItemMark.Warning : ItemMark.Missing
                });
            }
        }

        public static string List(UiText text, IReadOnlyList<ItemAmount> amounts)
        {
            var parts = new List<string>();
            foreach (var amount in amounts)
            {
                parts.Add(text.Get("ui.amount", text.Name(amount.ItemId), amount.Quantity));
            }
            return string.Join(", ", parts);
        }
    }
}
