using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Story;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>
    /// The creature tables as they were when Golden/creatures.json was recorded, so tuning the real tables
    /// does not break tests of the rules.
    /// </summary>
    internal sealed class CreatureTables : IContentDatabase
    {
        private readonly Dictionary<string, List<TableRow>> _tables = new();
        private readonly ContentTable<HitReactionDef> _hitReactions = new("HitReaction");
        private readonly ContentTable<AttackDef> _attacks = new("AttackPattern");
        private readonly ContentTable<CreatureDef> _creatures = new("CreatureDefinition");

        /// <param name="standsStill">Calm animals stay where they are, for comparing exact paths.</param>
        public CreatureTables(bool standsStill)
        {
            foreach (var table in ((JObject)Golden["tables"]).Properties())
            {
                var keys = table.Name == "ThamSoDon" ? new[] { "Table", "RowID", "Field" } : new string[0];
                _tables[table.Name] = CsvTable.Parse(table.Name, (string)table.Value, keys);
            }
            foreach (var row in _tables["HitReaction"])
            {
                _hitReactions.Add(row.Id, new HitReactionDef(row));
            }
            foreach (var row in _tables["AttackPattern"])
            {
                _attacks.Add(row.Id, new AttackDef(row, _hitReactions.Get(row.Text("HitReactionProfileID"))));
            }
            foreach (var row in _tables["CreatureDefinition"])
            {
                _creatures.Add(row.Id, Join(row, standsStill));
            }
        }

        public static JObject Golden { get; } = JObject.Parse(File.ReadAllText(Path.Combine(TestFolder(), "Golden", "creatures.json")));

        public IContentTable<CreatureDef> Creatures => _creatures;
        public IContentTable<AttackDef> Attacks => _attacks;
        public IContentTable<HitReactionDef> HitReactions => _hitReactions;
        public IContentTable<ItemDef> Items => throw new NotSupportedException();
        public IContentTable<RecipeDef> Recipes => throw new NotSupportedException();
        public IContentTable<EquipmentDef> Equipment => throw new NotSupportedException();
        public IContentTable<UpgradeDef> Upgrades => throw new NotSupportedException();
        public IContentTable<RoomDef> Rooms => throw new NotSupportedException();
        public IContentTable<MilestoneDef> Milestones => throw new NotSupportedException();
        public IContentTable<ShopEntryDef> ShopEntries => throw new NotSupportedException();
        public IContentTable<TradeProductDef> TradeProducts => throw new NotSupportedException();
        public IContentTable<ResourceNodeDef> ResourceNodes => throw new NotSupportedException();
        public IContentTable<LootTableDef> LootTables => throw new NotSupportedException();
        public IContentTable<SpawnEntryDef> SpawnEntries => throw new NotSupportedException();
        public IContentTable<RecoilDef> Recoils => throw new NotSupportedException();
        public IReadOnlyList<DialogueLineDef> Dialogue => throw new NotSupportedException();

        public IReadOnlyList<ITableRow> Rows(string table)
        {
            return _tables[table];
        }

        public WeaponLevelDef Weapon(string toolId, int level)
        {
            throw new NotSupportedException();
        }

        public MiningLevelDef Mining(string toolId, int level)
        {
            throw new NotSupportedException();
        }

        public float Number(string table, string row, string field)
        {
            return TryNumber(table, row, field, out var value) ? value : throw new KeyNotFoundException($"{table}/{row}/{field}");
        }

        public bool TryNumber(string table, string row, string field, out float value)
        {
            var found = Value(table, row, field);
            value = found?.Float("Value") ?? 0f;
            return found != null;
        }

        public string Word(string table, string row, string field)
        {
            return Value(table, row, field).Text("Value");
        }

        private TableRow Value(string table, string row, string field)
        {
            return _tables["ThamSoDon"].Find(r => r.Id == $"{table}/{row}/{field}");
        }

        private TableRow Row(string table, string id)
        {
            return _tables[table].Find(r => r.Id == id);
        }

        private CreatureDef Join(TableRow row, bool standsStill)
        {
            ITableRow ai = Row("AIProfile", row.Text("AIProfileID"));
            var attacks = new List<AttackDef>();
            if (row.Has("AttackSetID"))
            {
                foreach (var id in Row("AttackSet", row.Text("AttackSetID")).List("AttackIDs"))
                {
                    attacks.Add(_attacks.Get(id));
                }
            }
            return new CreatureDef(
                row,
                new CreatureStatsDef(Row("CreatureStats", row.Text("StatsProfileID"))),
                new CreatureMovementDef(Row("CreatureMovement", row.Text("MovementProfileID"))),
                new CreatureAiDef(standsStill ? new NoPatrolRow(ai) : ai),
                new PopulationDef(Row("PopulationProfile", row.Text("PopulationProfileID"))),
                new CaptureDef(Row("CaptureProfile", row.Text("CaptureProfileID"))),
                new StasisDef(Row("StasisProfile", row.Text("StasisProfileID"))),
                new CreatureSlowDef(Row("CreatureSlow", row.Id)),
                attacks);
        }

        private static string TestFolder([CallerFilePath] string path = null)
        {
            return Path.GetDirectoryName(path);
        }

        private sealed class NoPatrolRow : ITableRow
        {
            private readonly ITableRow _row;

            public NoPatrolRow(ITableRow row)
            {
                _row = row;
            }

            public string Id => _row.Id;

            public bool Has(string column) => _row.Has(column);

            public string Text(string column, string fallback = "") => _row.Text(column, fallback);

            public float Float(string column, float fallback = 0f) => column == "PatrolRadius" ? 0f : _row.Float(column, fallback);

            public int Int(string column, int fallback = 0) => _row.Int(column, fallback);

            public bool Bool(string column, bool fallback = false) => _row.Bool(column, fallback);

            public IReadOnlyList<string> List(string column) => _row.List(column);
        }
    }
}
