using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Which picture a node shows.</summary>
    public static class NodeLook
    {
        public const string LooseKind = "Loose";
        public const string MinedKind = "Node";
        public const string ContainerKind = "Container";

        private const string DeadBoss = "Dead";
        private const float LightlyCracked = 0.67f;
        private const float HeavilyCracked = 0.34f;

        public static string StateOf(MapNode node)
        {
            if (node.Definition.Id == GameIds.Boss)
            {
                return DeadBoss;
            }
            if (node.IsDone)
            {
                return VisualStates.Used;
            }
            if (node.Definition.MaxDurability <= 0f)
            {
                return VisualStates.Default;
            }
            var left = node.Durability / node.Definition.MaxDurability;
            return left <= HeavilyCracked ? VisualStates.Crack2
                : left <= LightlyCracked ? VisualStates.Crack1
                : VisualStates.Default;
        }

        /// <summary>A picked up item is gone and a mined out node has flown apart; open boxes stay.</summary>
        public static bool IsVisible(MapNode node)
        {
            return !node.IsDone || (node.Definition.Kind != LooseKind && node.Definition.Kind != MinedKind);
        }

        public static string FloatIdOf(MapNode node)
        {
            return node.Definition.Kind switch
            {
                LooseKind => FloatIds.Pickup,
                ContainerKind => FloatIds.Container,
                _ => FloatIds.Rock
            };
        }
    }
}
