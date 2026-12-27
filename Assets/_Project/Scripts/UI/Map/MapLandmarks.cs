using System.Collections.Generic;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>Goes through the named marks of the map from left to right, and round again.</summary>
    public static class MapLandmarks
    {
        /// <param name="chosen">Position of the mark chosen now; null = none yet.</param>
        /// <param name="step">+1 = the next to the right, -1 = to the left.</param>
        /// <returns>Position of the new choice, or the old one when no mark has a name.</returns>
        public static Vector2? Next(IReadOnlyList<MapSignModel> signs, MapProjection projection, Vector2? chosen, int step)
        {
            MapSignModel? best = null;
            MapSignModel? wrapped = null;
            foreach (var sign in signs)
            {
                if (string.IsNullOrEmpty(sign.Name))
                {
                    continue;
                }
                if (IsBefore(projection, sign, wrapped, step))
                {
                    wrapped = sign;
                }
                if (chosen.HasValue && Order(projection, sign.Position, chosen.Value) * step > 0
                    && IsBefore(projection, sign, best, step))
                {
                    best = sign;
                }
            }
            return (best ?? wrapped)?.Position ?? chosen;
        }

        private static bool IsBefore(MapProjection projection, MapSignModel sign, MapSignModel? other, int step)
        {
            return !other.HasValue || Order(projection, sign.Position, other.Value.Position) * step < 0;
        }

        // Two marks above each other still need an order, or one of them could never be reached.
        private static int Order(MapProjection projection, Vector2 a, Vector2 b)
        {
            var onMap = projection.ToMap(a);
            var other = projection.ToMap(b);
            var byX = onMap.x.CompareTo(other.x);
            return byX != 0 ? byX : onMap.y.CompareTo(other.y);
        }
    }
}
