using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    public sealed class LootGroupDef
    {
        public LootGroupDef(ITableRow row, IReadOnlyList<LootEntryDef> entries)
        {
            Id = row.Id;
            IsGuaranteed = row.Text("RollMode") == "Guaranteed";
            MinRolls = row.Int("MinRollCount");
            MaxRolls = row.Int("MaxRollCount");
            HasReplacement = row.Bool("RollWithReplacement");
            Entries = entries;
        }

        public string Id { get; }

        /// <summary>Every entry drops, nothing is rolled.</summary>
        public bool IsGuaranteed { get; }

        public int MinRolls { get; }

        public int MaxRolls { get; }

        public bool HasReplacement { get; }

        public IReadOnlyList<LootEntryDef> Entries { get; }
    }
}
