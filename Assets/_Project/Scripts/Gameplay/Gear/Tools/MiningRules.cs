using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>Which tool opens which resource: the tag must match and the tier must reach (vat-pham.md S4, S5).</summary>
    public static class MiningRules
    {
        public static Verdict Check(IContentDatabase content, ResourceNodeDef node, string toolId, int level)
        {
            if (string.IsNullOrEmpty(node.RequiredToolTag))
            {
                return Verdict.Ok;
            }
            var stats = content.Mining(toolId, level);
            if (stats == null || !Contains(stats.ResourceTags, node.RequiredToolTag))
            {
                return NeedRightTool(content, node);
            }
            return stats.Tier < node.RequiredTier ? GearText.NeedTool(toolId, node.RequiredTier) : Verdict.Ok;
        }

        /// <summary>The reason naming the tool made for this resource.</summary>
        public static Verdict NeedRightTool(IContentDatabase content, ResourceNodeDef node)
        {
            var tools = content.Equipment.All;
            for (var i = 0; i < tools.Count; i++)
            {
                var stats = content.Mining(tools[i].Id, 1);
                if (stats != null && Contains(stats.ResourceTags, node.RequiredToolTag))
                {
                    return GearText.NeedTool(tools[i].Id, node.RequiredTier);
                }
            }
            return GearText.NoEffect;
        }

        private static bool Contains(IReadOnlyList<string> tags, string tag)
        {
            for (var i = 0; i < tags.Count; i++)
            {
                if (tags[i] == tag)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
