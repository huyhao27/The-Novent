using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Gear.Cargo
{
    public static class ItemWeight
    {
        private const double GramsPerKg = 1000.0;

        /// <summary>Whole grams of one unit. Blueprints and tools do not count (vat-pham.md 2.1).</summary>
        public static int GramsOf(IContentDatabase content, string itemId)
        {
            if (itemId.StartsWith(GameIds.BlueprintPrefix, StringComparison.Ordinal)
                || itemId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal))
            {
                return 0;
            }
            return ToGrams(content.Items.Get(itemId).UnitWeightKg);
        }

        public static int ToGrams(float kilograms)
        {
            return (int)Math.Floor(kilograms * GramsPerKg + 0.5);
        }
    }
}
