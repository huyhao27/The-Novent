using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>The boss room, read from the zones and marks of the map.</summary>
    public sealed class BossArena
    {
        public const string ZoneId = "C6";
        public const string CoreMarkId = "CORE";
        public const string AnchorMarkKind = "BossAnchor";

private BossArena(Rect area, Vector2 core, float coreRadius, IReadOnlyList<MapMark> anchors, MapSolid door)
        {
            Area = area;
            Core = core;
            CoreRadius = coreRadius;
            Anchors = anchors;
            Door = door;
        }

        /// <summary>Neither the boss nor what it calls leaves this.</summary>
        public Rect Area { get; }

        /// <summary>The room's energy core, which the boss nests around.</summary>
        public Vector2 Core { get; }

        /// <summary>Size of the solid the core stands in, 0 without one.</summary>
        public float CoreRadius { get; }

        public IReadOnlyList<MapMark> Anchors { get; }

        public MapSolid Door { get; }

        /// <summary>False when this space has no boss room.</summary>
        public static bool TryRead(MapScene scene, out BossArena arena)
        {
            arena = null;
            MapZone zone = null;
            foreach (var candidate in scene.Zones)
            {
                zone = candidate.Id == ZoneId ? candidate : zone;
            }
            MapMark core = null;
            var anchors = new List<MapMark>();
            foreach (var mark in scene.Marks)
            {
                core = mark.Id == CoreMarkId ? mark : core;
                if (mark.Kind == AnchorMarkKind)
                {
                    anchors.Add(mark);
                }
            }
            if (zone == null || core == null || anchors.Count == 0)
            {
                return false;
            }
            MapSolid door = null;
            foreach (var candidate in scene.Doors)
            {
                if (candidate.Id == "D2")
                {
                    door = candidate;
                    break;
                }
            }
            arena = new BossArena(BoundsOf(zone.Outline), core.Position, PillarRadius(scene, core.Position), anchors, door);
            return true;
        }

        private static float PillarRadius(MapScene scene, Vector2 core)
        {
            foreach (var solid in scene.Geometry.Solids)
            {
                if (solid.IsCircle && Vector2.Distance(solid.Center, core) < solid.Radius)
                {
                    return solid.Radius;
                }
            }
            return 0f;
        }

        private static Rect BoundsOf(IReadOnlyList<Vector2> outline)
        {
            var min = outline[0];
            var max = outline[0];
            for (var i = 1; i < outline.Count; i++)
            {
                min = Vector2.Min(min, outline[i]);
                max = Vector2.Max(max, outline[i]);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
