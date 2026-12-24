using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>MiningToolStats.csv: one mining tool at one level.</summary>
    public sealed class MiningLevelDef
    {
        public MiningLevelDef(ITableRow row)
        {
            ToolId = row.Text("EquipmentID");
            Level = row.Int("Level", 1);
            Tier = row.Int("MiningTier", 1);
            ResourceTags = row.List("CompatibleResourceTags");
            Damage = row.Float("MiningDamage");
            HitInterval = row.Float("MiningHitInterval");
            Range = row.Float("MiningRange");
        }

        public string ToolId { get; }

        public int Level { get; }

        public int Tier { get; }

        public IReadOnlyList<string> ResourceTags { get; }

        public float Damage { get; }

        public float HitInterval { get; }

        public float Range { get; }
    }
}
