using System.Collections.Generic;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>
    /// Every design number of the game, read once at start from Content/Tables. The CSV files are the
    /// single source: change a number there and it changes everywhere.
    /// </summary>
    public interface IContentDatabase
    {
        IContentTable<ItemDef> Items { get; }
        IContentTable<RecipeDef> Recipes { get; }
        IContentTable<EquipmentDef> Equipment { get; }
        IContentTable<UpgradeDef> Upgrades { get; }
        IContentTable<RoomDef> Rooms { get; }
        IContentTable<MilestoneDef> Milestones { get; }
        IContentTable<ShopEntryDef> ShopEntries { get; }
        IContentTable<TradeProductDef> TradeProducts { get; }
        IContentTable<ResourceNodeDef> ResourceNodes { get; }
        IContentTable<LootTableDef> LootTables { get; }
        IContentTable<SpawnEntryDef> SpawnEntries { get; }
        IContentTable<CreatureDef> Creatures { get; }
        IContentTable<AttackDef> Attacks { get; }
        IContentTable<HitReactionDef> HitReactions { get; }
        IContentTable<RecoilDef> Recoils { get; }

        /// <summary>Lines of every dialogue scene, in order.</summary>
        IReadOnlyList<DialogueLineDef> Dialogue { get; }

        /// <summary>Raw rows of any table, for numbers only one module or view reads. Throws when the table is missing.</summary>
        IReadOnlyList<ITableRow> Rows(string table);

        /// <summary>Weapon numbers for a tool at a level; null when that tool is not a weapon.</summary>
        WeaponLevelDef Weapon(string toolId, int level);

        /// <summary>Mining numbers for a tool at a level; null when that tool does not mine.</summary>
        MiningLevelDef Mining(string toolId, int level);

        /// <summary>A single value from ThamSoDon.csv. Throws when missing.</summary>
        float Number(string table, string row, string field);

        bool TryNumber(string table, string row, string field, out float value);

        string Word(string table, string row, string field);
    }
}
