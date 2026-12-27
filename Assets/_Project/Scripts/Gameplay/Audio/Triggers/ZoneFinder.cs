using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>Which area of a scene a point is in.</summary>
    public static class ZoneFinder
    {
        /// <summary>Null between areas.</summary>
        public static string Find(MapScene scene, Vector2 point)
        {
            for (var i = 0; i < scene.Zones.Count; i++)
            {
                if (Contains(scene.Zones[i].Outline, point))
                {
                    return scene.Zones[i].Id;
                }
            }
            return null;
        }

        // Even-odd test.
        private static bool Contains(IReadOnlyList<Vector2> outline, Vector2 point)
        {
            var isInside = false;
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                var a = outline[i];
                var b = outline[j];
                if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    isInside = !isInside;
                }
            }
            return isInside;
        }
    }
}
