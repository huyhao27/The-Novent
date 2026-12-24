using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Content
{
    /// <summary>
    /// Parses every table and joins the references between them up front, so a typo in data fails at
    /// start with the table, row and column instead of in the middle of a trip.
    /// </summary>
    public sealed class ContentDatabase : IContentDatabase
    {
        private const string SingleValues = "ThamSoDon";

        // Tables whose rows are not identified by their first column alone.
        private static readonly Dictionary<string, string[]> s_keys = new()
        {
            { "ThamSoDon", new[] { "Table", "RowID", "Field" } },
            { "Ingredient", new[] { "RecipeID", "RequiredItemID" } },
            { "Dialogue", new[] { "SceneID", "LineID" } },
        };

        private readonly Dictionary<string, List<TableRow>> _tables = new();
        private readonly Dictionary<string, IReadOnlyList<ITableRow>> _rows = new();
        private readonly Dictionary<(string, string, string), TableRow> _values = new();
        private readonly Dictionary<(string, int), WeaponLevelDef> _weapons = new();
        private readonly Dictionary<(string, int), MiningLevelDef> _mining = new();
        private readonly List<DialogueLineDef> _dialogue = new();

        private readonly ContentTable<ItemDef> _items = new("ItemDefinition");
        private readonly ContentTable<RecipeDef> _recipes = new("Ingredient");
        private readonly ContentTable<EquipmentDef> _equipment = new("Equipment");
        private readonly ContentTable<UpgradeDef> _upgrades = new("UpgradeLevel");
        private readonly ContentTable<RoomDef> _rooms = new("Room");
        private readonly ContentTable<MilestoneDef> _milestones = new("Milestone");
        private readonly ContentTable<ShopEntryDef> _shopEntries = new("ShopEntry");
        private readonly ContentTable<TradeProductDef> _tradeProducts = new("TradeProduct");
        private readonly ContentTable<ResourceNodeDef> _resourceNodes = new("ResourceNode");
        private readonly ContentTable<LootTableDef> _lootTables = new("LootGroup");
        private readonly ContentTable<SpawnEntryDef> _spawnEntries = new("SpawnEntry");
        private readonly ContentTable<CreatureDef> _creatures = new("CreatureDefinition");
        private readonly ContentTable<AttackDef> _attacks = new("AttackPattern");
        private readonly ContentTable<HitReactionDef> _hitReactions = new("HitReaction");
        private readonly ContentTable<RecoilDef> _recoils = new("RecoilProfile");

        /// <param name="tables">Table name (file name without extension) to csv text.</param>
        public ContentDatabase(IReadOnlyDictionary<string, string> tables)
        {
            if (tables == null)
            {
                throw new ArgumentNullException(nameof(tables));
            }
            foreach (var pair in tables)
            {
                s_keys.TryGetValue(pair.Key, out var keys);
                var rows = CsvTable.Parse(pair.Key, pair.Value, keys);
                _tables.Add(pair.Key, rows);
                _rows.Add(pair.Key, rows.ToArray());
            }

            LoadValues();
            Load("ItemDefinition", _items, row => new ItemDef(row));
            Load("Equipment", _equipment, row => new EquipmentDef(row));
            Load("UpgradeLevel", _upgrades, row => new UpgradeDef(row));
            Load("Room", _rooms, row => new RoomDef(row));
            Load("Milestone", _milestones, row => new MilestoneDef(row));
            Load("ShopEntry", _shopEntries, row => new ShopEntryDef(row));
            Load("TradeProduct", _tradeProducts, row => new TradeProductDef(row));
            Load("ResourceNode", _resourceNodes, row => new ResourceNodeDef(row));
            Load("SpawnEntry", _spawnEntries, row => new SpawnEntryDef(row));
            Load("HitReaction", _hitReactions, row => new HitReactionDef(row));
            Load("RecoilProfile", _recoils, row => new RecoilDef(row));
            Load("AttackPattern", _attacks,
                row => new AttackDef(row, Require(_hitReactions, row, "HitReactionProfileID")));
            LoadRecipes();
            LoadLootTables();
            LoadCreatures();
            LoadToolStats();
            foreach (var row in Table("Dialogue"))
            {
                _dialogue.Add(new DialogueLineDef(
                    row.Text("SceneID"), row.Text("LineID"), row.Text("SpeakerID"), row.Text("PortraitID", null)));
            }
        }

        public IContentTable<ItemDef> Items => _items;
        public IContentTable<RecipeDef> Recipes => _recipes;
        public IContentTable<EquipmentDef> Equipment => _equipment;
        public IContentTable<UpgradeDef> Upgrades => _upgrades;
        public IContentTable<RoomDef> Rooms => _rooms;
        public IContentTable<MilestoneDef> Milestones => _milestones;
        public IContentTable<ShopEntryDef> ShopEntries => _shopEntries;
        public IContentTable<TradeProductDef> TradeProducts => _tradeProducts;
        public IContentTable<ResourceNodeDef> ResourceNodes => _resourceNodes;
        public IContentTable<LootTableDef> LootTables => _lootTables;
        public IContentTable<SpawnEntryDef> SpawnEntries => _spawnEntries;
        public IContentTable<CreatureDef> Creatures => _creatures;
        public IContentTable<AttackDef> Attacks => _attacks;
        public IContentTable<HitReactionDef> HitReactions => _hitReactions;
        public IContentTable<RecoilDef> Recoils => _recoils;

        public IReadOnlyList<DialogueLineDef> Dialogue => _dialogue;

        public IReadOnlyList<ITableRow> Rows(string table)
        {
            if (_rows.TryGetValue(table, out var rows))
            {
                return rows;
            }
            throw new KeyNotFoundException($"No table '{table}'.");
        }

        public WeaponLevelDef Weapon(string toolId, int level)
        {
            return _weapons.TryGetValue((toolId, level), out var weapon) ? weapon : null;
        }

        public MiningLevelDef Mining(string toolId, int level)
        {
            return _mining.TryGetValue((toolId, level), out var mining) ? mining : null;
        }

        public float Number(string table, string row, string field)
        {
            if (TryNumber(table, row, field, out var value))
            {
                return value;
            }
            throw Missing(table, row, field);
        }

        public bool TryNumber(string table, string row, string field, out float value)
        {
            if (_values.TryGetValue((table, row, field), out var found) && found.Has("Value"))
            {
                value = found.Float("Value");
                return true;
            }
            value = 0f;
            return false;
        }

        public string Word(string table, string row, string field)
        {
            if (_values.TryGetValue((table, row, field), out var found) && found.Has("Value"))
            {
                return found.Text("Value");
            }
            throw Missing(table, row, field);
        }

        private static KeyNotFoundException Missing(string table, string row, string field)
        {
            return new KeyNotFoundException($"Table '{SingleValues}' has no value for {table}, {row}, {field}.");
        }

        private List<TableRow> Table(string name)
        {
            if (_tables.TryGetValue(name, out var rows))
            {
                return rows;
            }
            throw new InvalidOperationException($"Table '{name}' is missing from the content.");
        }

        private void Load<T>(string name, ContentTable<T> target, Func<TableRow, T> create) where T : class
        {
            foreach (var row in Table(name))
            {
                target.Add(row.Id, create(row));
            }
        }

        private static T Require<T>(ContentTable<T> table, TableRow row, string column) where T : class
        {
            var id = row.Text(column);
            if (table.TryGet(id, out var definition))
            {
                return definition;
            }
            throw row.Invalid(column, $"there is no '{id}' in the table it points to");
        }

        private static Dictionary<string, TableRow> Index(List<TableRow> rows)
        {
            var index = new Dictionary<string, TableRow>(rows.Count);
            foreach (var row in rows)
            {
                index.Add(row.Id, row);
            }
            return index;
        }

        private static TableRow Require(Dictionary<string, TableRow> index, TableRow from, string column)
        {
            var id = from.Text(column);
            if (index.TryGetValue(id, out var row))
            {
                return row;
            }
            throw from.Invalid(column, $"there is no '{id}' in the table it points to");
        }

        private void LoadValues()
        {
            foreach (var row in Table(SingleValues))
            {
                _values.Add((row.Text("Table"), row.Text("RowID"), row.Text("Field")), row);
            }
        }

        private void LoadRecipes()
        {
            var order = new List<string>();
            var uses = new Dictionary<string, string>();
            var inputs = new Dictionary<string, List<ItemAmount>>();
            foreach (var row in Table("Ingredient"))
            {
                var id = row.Text("RecipeID");
                var use = row.Text("Use");
                if (!inputs.TryGetValue(id, out var list))
                {
                    order.Add(id);
                    uses.Add(id, use);
                    inputs.Add(id, list = new List<ItemAmount>());
                }
                else if (uses[id] != use)
                {
                    throw row.Invalid("Use", $"recipe '{id}' is also marked '{uses[id]}'");
                }
                var quantity = row.Int("RequiredQuantity");
                if (quantity <= 0)
                {
                    throw row.Invalid("RequiredQuantity", "must be at least 1");
                }
                list.Add(new ItemAmount(row.Text("RequiredItemID"), quantity));
            }

            var outputs = new Dictionary<string, string>();
            foreach (var row in Table("RecipeOutput"))
            {
                if (!inputs.ContainsKey(row.Id))
                {
                    throw row.Invalid("RecipeID", $"no ingredient uses recipe '{row.Id}'");
                }
                outputs.Add(row.Id, row.Text("OutputID"));
            }
            foreach (var row in Table("TradeProduct"))
            {
                var recipeId = row.Text("RecipeID");
                if (!inputs.ContainsKey(recipeId) || outputs.ContainsKey(recipeId))
                {
                    throw row.Invalid("RecipeID", $"recipe '{recipeId}' is unknown or already has an output");
                }
                outputs.Add(recipeId, row.Id);
            }

            foreach (var id in order)
            {
                outputs.TryGetValue(id, out var output);
                _recipes.Add(id, new RecipeDef(id, uses[id], output, inputs[id]));
            }
        }

        private void LoadLootTables()
        {
            var groups = Index(Table("LootGroup"));
            var entries = new Dictionary<string, List<LootEntryDef>>();
            foreach (var row in Table("LootEntry"))
            {
                var group = Require(groups, row, "LootGroupID");
                if (!entries.TryGetValue(group.Id, out var list))
                {
                    entries.Add(group.Id, list = new List<LootEntryDef>());
                }
                list.Add(new LootEntryDef(row));
            }

            var order = new List<string>();
            var tables = new Dictionary<string, List<LootGroupDef>>();
            foreach (var row in Table("LootGroup"))
            {
                if (!entries.TryGetValue(row.Id, out var list))
                {
                    throw row.Invalid("LootGroupID", "no loot entry belongs to this group");
                }
                var tableId = row.Text("LootTableID");
                if (!tables.TryGetValue(tableId, out var tableGroups))
                {
                    order.Add(tableId);
                    tables.Add(tableId, tableGroups = new List<LootGroupDef>());
                }
                tableGroups.Add(new LootGroupDef(row, list));
            }
            foreach (var id in order)
            {
                _lootTables.Add(id, new LootTableDef(id, tables[id]));
            }

            foreach (var row in Table("ResourceNode"))
            {
                if (row.Has("LootTableID"))
                {
                    Require(_lootTables, row, "LootTableID");
                }
            }
        }

        private void LoadCreatures()
        {
            var stats = Index(Table("CreatureStats"));
            var movement = Index(Table("CreatureMovement"));
            var ai = Index(Table("AIProfile"));
            var population = Index(Table("PopulationProfile"));
            var capture = Index(Table("CaptureProfile"));
            var stasis = Index(Table("StasisProfile"));
            var slow = Index(Table("CreatureSlow"));

            var attackSets = new Dictionary<string, AttackDef[]>();
            foreach (var row in Table("AttackSet"))
            {
                var ids = row.List("AttackIDs");
                var attacks = new AttackDef[ids.Count];
                for (var i = 0; i < ids.Count; i++)
                {
                    if (!_attacks.TryGet(ids[i], out attacks[i]))
                    {
                        throw row.Invalid("AttackIDs", $"there is no attack '{ids[i]}'");
                    }
                }
                attackSets.Add(row.Id, attacks);
            }

            foreach (var row in Table("CreatureDefinition"))
            {
                var attacks = Array.Empty<AttackDef>();
                if (row.Has("AttackSetID") && !attackSets.TryGetValue(row.Text("AttackSetID"), out attacks))
                {
                    throw row.Invalid("AttackSetID", $"there is no attack set '{row.Text("AttackSetID")}'");
                }
                if (!slow.TryGetValue(row.Id, out var slowRow))
                {
                    throw row.Invalid("CreatureDefinitionID", "CreatureSlow has no row for this species");
                }
                _creatures.Add(row.Id, new CreatureDef(
                    row,
                    new CreatureStatsDef(Require(stats, row, "StatsProfileID")),
                    new CreatureMovementDef(Require(movement, row, "MovementProfileID")),
                    new CreatureAiDef(Require(ai, row, "AIProfileID")),
                    new PopulationDef(Require(population, row, "PopulationProfileID")),
                    new CaptureDef(Require(capture, row, "CaptureProfileID")),
                    new StasisDef(Require(stasis, row, "StasisProfileID")),
                    new CreatureSlowDef(slowRow),
                    attacks));
            }
        }

        private void LoadToolStats()
        {
            foreach (var row in Table("EquipmentLevelStats"))
            {
                Require(_equipment, row, "EquipmentID");
                var weapon = new WeaponLevelDef(row);
                _weapons.Add((weapon.ToolId, weapon.Level), weapon);
            }
            foreach (var row in Table("MiningToolStats"))
            {
                Require(_equipment, row, "EquipmentID");
                var mining = new MiningLevelDef(row);
                _mining.Add((mining.ToolId, mining.Level), mining);
            }
        }
    }
}
