using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>Rolls loot tables. Same stream, same loot.</summary>
    internal static class LootRoller
    {
        public static List<ItemAmount> Roll(LootTableDef table, Mulberry32 random)
        {
            var loot = new List<ItemAmount>();
            foreach (LootGroupDef group in table.Groups)
            {
                if (group.IsGuaranteed)
                {
                    foreach (LootEntryDef entry in group.Entries)
                    {
                        Add(loot, entry, random);
                    }

                    continue;
                }

                var pool = new List<LootEntryDef>(group.Entries);
                int rolls = random.Between(group.MinRolls, group.MaxRolls);
                for (int i = 0; i < rolls && pool.Count > 0; i++)
                {
                    int index = random.WeightedIndex(pool, entry => entry.Weight);
                    Add(loot, pool[index], random);
                    if (!group.HasReplacement)
                    {
                        pool.RemoveAt(index);
                    }
                }
            }

            return loot;
        }

        private static void Add(List<ItemAmount> loot, LootEntryDef entry, Mulberry32 random)
        {
            int quantity = random.Between(entry.MinQuantity, entry.MaxQuantity);
            int index = loot.FindIndex(item => item.ItemId == entry.ItemId);
            if (index < 0)
            {
                loot.Add(new ItemAmount(entry.ItemId, quantity));
            }
            else
            {
                loot[index] = new ItemAmount(entry.ItemId, loot[index].Quantity + quantity);
            }
        }
    }
}
