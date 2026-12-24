using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>LootGroup.csv joined with LootEntry.csv: every group is rolled once per table.</summary>
    public sealed class LootTableDef
    {
        public LootTableDef(string id, IReadOnlyList<LootGroupDef> groups)
        {
            Id = id;
            Groups = groups;
        }

        public string Id { get; }

        public IReadOnlyList<LootGroupDef> Groups { get; }
    }
}
