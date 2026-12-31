using System;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>UpgradeLevel.csv.</summary>
    public sealed class UpgradeDef
    {
        public UpgradeDef(ITableRow row)
        {
            Id = row.Id;
            TargetId = row.Text("TargetID");
            FromLevel = row.Int("FromLevel");
            ToLevel = row.Int("ToLevel");
            CostRecipeId = row.Text("CostRecipeID");
            Price = row.Int("PriceAmount");
            Effect = row.Text("Effect");
        }

        public string Id { get; }

        /// <summary>A tool id, or a SuitPart name (Oxygen, Cargo, Thruster, Suit).</summary>
        public string TargetId { get; }

        public int FromLevel { get; }

        public int ToLevel { get; }

        public bool IsToolPurchase => FromLevel == 0 && ToLevel == 1
            && TargetId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal);

        public string CostRecipeId { get; }

        /// <summary>Tally.</summary>
        public int Price { get; }

        public string Effect { get; }
    }
}
