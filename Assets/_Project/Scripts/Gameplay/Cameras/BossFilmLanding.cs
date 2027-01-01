using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>GD-184 view-only resting place. Loot and collision stay where the host put them.</summary>
    internal static class BossFilmLanding
    {
        private const string ArenaId = "C6";
        private const string CoreId = "CORE";
        // Corpse footprints in web 164 trum-3d/so-tam.mjs (x, z, radius).
        private static readonly Vector3[] s_footprint =
        {
            new(-0.5f, 3.6f, 0.3f), new(-0.9f, 2.7f, 0.65f), new(-0.7f, 1.5f, 0.95f),
            new(-0.2f, 0.5f, 1.2f), new(0.5f, -0.4f, 1.25f), new(1.1f, -1.4f, 1.15f),
            new(1f, -2.7f, 1.15f), new(-1.2f, -2.1f, 0.4f), new(-2.8f, 0.4f, 0.5f), new(1.7f, 1.1f, 0.5f)
        };

        public static (Vector2 Center, bool IsMirrored) Find(MapScene scene, Vector2 death, Vector2 player, CameraSettings settings)
        {
            MapZone arena = null;
            MapMark core = null;
            foreach (var zone in scene.Zones)
            {
                if (zone.Id == ArenaId)
                {
                    arena = zone;
                    break;
                }
            }
            foreach (var mark in scene.Marks)
            {
                if (mark.Id == CoreId)
                {
                    core = mark;
                    break;
                }
            }
            if (arena == null || core == null || arena.Outline.Count == 0)
            {
                return (death, false);
            }

            var min = arena.Outline[0];
            var max = min;
            foreach (var point in arena.Outline)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            var pillarRadius = 0f;
            foreach (var solid in scene.Geometry.Solids)
            {
                if (solid.IsCircle && Vector2.Distance(solid.Center, core.Position) < solid.Radius)
                {
                    pillarRadius = solid.Radius;
                    break;
                }
            }

            var best = death;
            var isMirrored = false;
            var bestCost = float.PositiveInfinity;
            for (var side = 0; side < 2; side++)
            {
                for (var x = min.x + settings.FilmBodySearchInset; x < max.x; x += settings.FilmBodySearchStep)
                {
                    for (var z = min.y + settings.FilmBodySearchInset; z < max.y; z += settings.FilmBodySearchStep)
                    {
                        var at = new Vector2(x, z);
                        var cost = Vector2.Distance(at, death);
                        if (cost >= bestCost)
                        {
                            continue;
                        }

                        var blocksPlayer = false;
                        foreach (var part in s_footprint)
                        {
                            var center = at + (side == 0 ? new Vector2(part.x, part.y) : new Vector2(part.y, part.x));
                            var radius = part.z;
                            if (center.x - radius <= min.x || center.x + radius >= max.x
                                || center.y - radius <= min.y || center.y + radius >= max.y
                                || Vector2.Distance(center, core.Position) <= radius + pillarRadius)
                            {
                                cost = float.PositiveInfinity;
                                break;
                            }

                            var offset = player - center;
                            var depth = Vector2.Dot(offset, IsoView.PlaneAway);
                            var across = Vector2.Dot(offset, IsoView.PlaneRight);
                            blocksPlayer |= depth > -radius - 0.4f && depth < 2.4f * radius - 0.4f
                                && Mathf.Abs(across) < radius + 0.1f;
                        }
                        if (blocksPlayer)
                        {
                            cost += settings.FilmBodyBlockingPenalty;
                        }
                        if (cost < bestCost)
                        {
                            bestCost = cost;
                            best = at;
                            isMirrored = side != 0;
                        }
                    }
                }
            }
            return (best, isMirrored);
        }
    }
}
