using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    internal static class StickAimAssist
    {
        // Web 164 HUT_TAY overrides the touch window and strength for every candidate type.
        private const float Window = 6f * Mathf.Deg2Rad;
        private const float Strength = 0.5f;

        public static Vector2 Of(ToolContext context, ITool tool, Vector2 origin, Vector2 direction)
        {
            if (tool == null || context.Scene == null)
            {
                return direction;
            }

            var offset = tool is MiningTool
                ? Angle(direction, NearestNode(context, origin, tool.Range + context.Settings.NodeRadius))
                : WeaponOffset(context, tool, origin, direction);
            if (Mathf.Abs(offset) > Window + 1e-9f || offset == 0f)
            {
                return direction;
            }
            var angle = Mathf.Atan2(direction.y, direction.x) + offset * Strength;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static Vector2 NearestNode(ToolContext context, Vector2 origin, float range)
        {
            var nearest = Vector2.zero;
            var bestSquared = range * range;
            var nodes = context.Scene.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var offset = node.Position - origin;
                var squared = offset.sqrMagnitude;
                if (!node.IsDone && node.Definition.Kind == NodeKinds.Node
                    && (squared < bestSquared || (squared == bestSquared && nearest == Vector2.zero)))
                {
                    bestSquared = squared;
                    nearest = offset;
                }
            }
            return nearest;
        }

        private static float WeaponOffset(ToolContext context, ITool tool, Vector2 origin, Vector2 direction)
        {
            if (tool.Id == GameIds.PlasmaTether && tool.Beam.IsActive)
            {
                return context.Creatures.TryGet(tool.Beam.TargetId, out var held)
                    ? Angle(direction, held.Position - origin) : 0f;
            }

            var rangeSquared = tool.Range * tool.Range;
            var bestAngle = float.PositiveInfinity;
            var bestPriority = 0;
            var creatures = context.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var creature = creatures[i];
                var offset = creature.Position - origin;
                if (creature.Hp <= 0f || offset.sqrMagnitude > rangeSquared)
                {
                    continue;
                }

                // A boss part in range takes precedence even if it is outside the stick's angle.
                var priority = creature.SpeciesId != GameIds.Boss ? 0 : creature.HitSegmentEnd.HasValue ? 3
                    : context.Creatures.Boss is { IsCoreOpen: true } ? 2 : 1;
                var angle = priority == 1 ? float.PositiveInfinity : Angle(direction, offset);
                if (priority > bestPriority || (priority == bestPriority && Mathf.Abs(angle) < Mathf.Abs(bestAngle)))
                {
                    bestPriority = priority;
                    bestAngle = angle;
                }
            }
            if (bestPriority == 0 && context.PracticeSpot is Vector2 spot && (spot - origin).sqrMagnitude <= rangeSquared)
            {
                var angle = Angle(direction, spot - origin);
                if (Mathf.Abs(angle) < Mathf.Abs(bestAngle))
                {
                    bestAngle = angle;
                }
            }
            return bestAngle;
        }

        private static float Angle(Vector2 direction, Vector2 target)
        {
            if (target == Vector2.zero)
            {
                return float.PositiveInfinity;
            }
            var cross = direction.x * target.y - direction.y * target.x;
            return Mathf.Atan2(cross, Vector2.Dot(direction, target));
        }
    }
}
