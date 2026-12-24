using System;
using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Map.Generation;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;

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
