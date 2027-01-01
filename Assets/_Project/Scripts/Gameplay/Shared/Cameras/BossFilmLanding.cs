using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>GD-184 view-only resting place. Loot and collision stay where the host put them.</summary>
    public static class BossFilmLanding
    {
        private const string ArenaId = "C6";
        public const string CoreId = "CORE";
        private const double SearchInset = 1.0;
        private const double SearchStep = 0.2;
        // Corpse footprints in web 164 creature/so-tam.mjs (x, z, radius).
        private static readonly Vector3[] s_footprint =
        {
            new(-0.5f, 3.6f, 0.3f), new(-0.9f, 2.7f, 0.65f), new(-0.7f, 1.5f, 0.95f),
            new(-0.2f, 0.5f, 1.2f), new(0.5f, -0.4f, 1.25f), new(1.1f, -1.4f, 1.15f),
            new(1f, -2.7f, 1.15f), new(-1.2f, -2.1f, 0.4f), new(-2.8f, 0.4f, 0.5f), new(1.7f, 1.1f, 0.5f)
        };

        public static (Vector2 Center, bool IsMirrored) Find(MapScene scene, Vector2 death)
        {
            if (!TryGetArenaBounds(scene, out var min, out var max) || scene.Geometry == null)
            {
                return (death, false);
            }

            // Door state can arrive at different times on each peer. Use the baked shapes.
            var solids = scene.Geometry.Solids;
            var shapes = new SolidShape[solids.Count];
            for (var i = 0; i < shapes.Length; i++)
            {
                shapes[i] = SolidShape.Of(solids[i]);
            }

            var best = death;
            var isMirrored = false;
            var bestCost = double.PositiveInfinity;
            for (var side = 0; side < 2; side++)
            {
                for (var x = min.x + SearchInset; x < max.x; x += SearchStep)
                {
                    for (var z = min.y + SearchInset; z < max.y; z += SearchStep)
                    {
                        var dx = x - death.x;
                        var dz = z - death.y;
                        var cost = dx * dx + dz * dz;
                        if (cost < bestCost && Fits(x, z, side != 0, min, max, shapes))
                        {
                            bestCost = cost;
                            best = new Vector2((float)x, (float)z);
                            isMirrored = side != 0;
                        }
                    }
                }
            }
            return (best, isMirrored);
        }

        public static bool IsInArena(MapScene scene, Vector2 position)
        {
            return TryGetArenaBounds(scene, out var min, out var max)
                && position.x >= min.x && position.x <= max.x
                && position.y >= min.y && position.y <= max.y;
        }

        private static bool TryGetArenaBounds(MapScene scene, out Vector2 min, out Vector2 max)
        {
            foreach (var zone in scene.Zones)
            {
                if (zone.Id != ArenaId || zone.Outline.Count == 0)
                {
                    continue;
                }
                min = max = zone.Outline[0];
                foreach (var point in zone.Outline)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                return true;
            }
            min = max = default;
            return false;
        }

        private static bool Fits(double x, double z, bool isMirrored, Vector2 min, Vector2 max, SolidShape[] shapes)
        {
            foreach (var part in s_footprint)
            {
                var cx = x + (isMirrored ? part.y : part.x);
                var cz = z + (isMirrored ? part.x : part.y);
                var radius = part.z;
                if (cx - radius <= min.x || cx + radius >= max.x || cz - radius <= min.y || cz + radius >= max.y)
                {
                    return false;
                }
                foreach (var shape in shapes)
                {
                    if (shape.DistanceTo(cx, cz) <= radius)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
