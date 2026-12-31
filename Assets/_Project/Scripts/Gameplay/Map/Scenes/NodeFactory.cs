using System;
using System.Collections.Generic;
using System.Globalization;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Map.Generation;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Map.Scenes
{
    /// <summary>
    /// Makes nodes with their loot already rolled. Each node has its own stream, so what one gives does not depend on
    /// which others exist or are opened first.
    /// </summary>
    internal sealed class NodeFactory
    {
        public const string BossLootId = GameIds.Boss + ":LOOT";
        private const string BossBoxId = "BOX-C6";
        private const string BossBoxContent = "SLV-112";
        private const string BossLootTable = "LT-191";
        private const string CinderBoxContent = "SLV-111";
        private const float AuthoredReplaceDistance = 1f;

        // Boxes of Cinder and the tool whose blueprint is always in them until it is home.
        private static readonly Dictionary<string, string> s_cinderBoxes = new()
        {
            ["BOX-C2"] = null,
            ["BOX-C3"] = GameIds.StasisGun,
            ["BOX-C5"] = GameIds.PlasmaRifle,
            ["BOX-C7"] = null
        };

        private readonly IContentDatabase _content;

        public NodeFactory(IContentDatabase content)
        {
            _content = content;
        }

        /// <summary>True for props that open; the boss room's box only does after the fight.</summary>
        public static bool IsCinderBox(string propId)
        {
            return s_cinderBoxes.ContainsKey(propId);
        }

        public List<MapNode> CreateBelt(uint seed, List<PlacedPoint> points)
        {
            Mulberry32 root = LootStream(seed);
            return points.ConvertAll(point => Create(point.Id, point.ContentId, point.Position, root));
        }

        /// <summary>
        /// Lays FirstTripNode over the generated belt, in path order: a node within 1 u of a row is replaced, else one
        /// is added. The loot is the row's, not rolled (web 164 datChuyenDau).
        /// </summary>
        public List<MapNode> PlaceAuthored(IReadOnlyList<MapNode> generated)
        {
            var nodes = new List<MapNode>(generated);
            var rows = new List<ITableRow>(_content.Rows("FirstTripNode"));
            rows.Sort((a, b) => a.Int("Order").CompareTo(b.Int("Order")));
            foreach (ITableRow row in rows)
            {
                var position = new Vector2(row.Float("PosX"), row.Float("PosZ"));
                int index = nodes.FindIndex(node => Vector2.Distance(node.Position, position) < AuthoredReplaceDistance);
                ResourceNodeDef definition = _content.ResourceNodes.Get(row.Text("ResourceNodeID"));
                var loot = new List<ItemAmount>();
                foreach (string entry in row.Text("LootFixed").Split(';'))
                {
                    string[] parts = entry.Split(':');
                    loot.Add(new ItemAmount(parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture)));
                }

                var authored = new MapNode(index < 0 ? row.Id : nodes[index].Id, definition,
                    index < 0 ? position : nodes[index].Position, definition.MaxDurability, loot);
                if (index < 0)
                {
                    nodes.Add(authored);
                }
                else
                {
                    nodes[index] = authored;
                }
            }

            return nodes;
        }

        public List<MapNode> CreateCinderBoxes(uint seed, List<CinderProp> props, Func<string, bool> isHome)
        {
            Mulberry32 root = LootStream(seed);
            var nodes = new List<MapNode>();
            foreach (CinderProp prop in props)
            {
                if (!s_cinderBoxes.TryGetValue(prop.Id, out string toolId))
                {
                    continue;
                }

                string blueprint = toolId == null ? null : _content.Equipment.Get(toolId).BlueprintId;
                bool addsBlueprint = blueprint != null && !isHome(blueprint);
                nodes.Add(Create(prop.Id, CinderBoxContent, prop.Position, root, addsBlueprint ? blueprint : null));
            }

            return nodes;
        }

        /// <summary>
        /// What stands in the boss room once the boss is down: the box, and its remains. The core is needed to finish
        /// the chapter, so it lies there on every trip until someone brings it home.
        /// </summary>
        public List<MapNode> CreateBossLoot(uint seed, CinderProp box, MapPoint remains, bool isFresh, Func<string, bool> isHome)
        {
            var root = new Mulberry32(Mulberry32.Hash(seed, "loot-boss"));
            var nodes = new List<MapNode> { Create(BossBoxId, BossBoxContent, box.Position, root) };
            bool isCoreHome = isHome(GameIds.BossCore);
            if (isCoreHome && !isFresh)
            {
                return nodes;
            }

            var loot = isFresh ? LootRoller.Roll(_content.LootTables.Get(BossLootTable), root) : new List<ItemAmount>();
            if (isCoreHome)
            {
                loot.RemoveAll(item => item.ItemId == GameIds.BossCore);
            }
            else if (!loot.Exists(item => item.ItemId == GameIds.BossCore))
            {
                loot.Add(new ItemAmount(GameIds.BossCore, 1));
            }

            nodes.Add(new MapNode(BossLootId, new ResourceNodeDef(new BossLootRow()), remains.ToVector(), 0f, loot));
            return nodes;
        }

        public static CinderProp BossBox(CinderData cinder)
        {
            return cinder.Prop(BossBoxId);
        }

        private static Mulberry32 LootStream(uint seed)
        {
            return new Mulberry32(Mulberry32.Hash(seed, "loot"));
        }

        private MapNode Create(string id, string contentId, MapPoint position, Mulberry32 root, string extraItem = null)
        {
            ResourceNodeDef definition = _content.ResourceNodes.Get(contentId);
            List<ItemAmount> loot = LootRoller.Roll(_content.LootTables.Get(definition.LootTableId), root.Fork(id));
            if (extraItem != null)
            {
                loot.Add(new ItemAmount(extraItem, 1));
            }

            return new MapNode(id, definition, position.ToVector(), definition.MaxDurability, loot);
        }

        /// <summary>The boss's remains are picked up like a loose item but are not in ResourceNode.csv.</summary>
        private sealed class BossLootRow : ITableRow
        {
            public string Id => GameIds.Boss;

            public bool Has(string column)
            {
                return column == "Kind" || column == "LootTableID";
            }

            public string Text(string column, string fallback = "")
            {
                return column == "Kind" ? "Loose" : column == "LootTableID" ? BossLootTable : fallback;
            }

            public float Float(string column, float fallback = 0f)
            {
                return fallback;
            }

            public int Int(string column, int fallback = 0)
            {
                return fallback;
            }

            public bool Bool(string column, bool fallback = false)
            {
                return fallback;
            }

            public IReadOnlyList<string> List(string column)
            {
                return Array.Empty<string>();
            }
        }
    }
}
