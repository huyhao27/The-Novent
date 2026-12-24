using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Where the buoys of the way home stand: along both long sides of the corridor.</summary>
    public static class BuoyLine
    {
        public static List<Vector2> Sites(Rect corridor, Vector2 airlock, MotionSettings settings)
        {
            var sites = new List<Vector2>();
            for (var z = corridor.yMin + settings.BuoySpacing / 2f; z < corridor.yMax; z += settings.BuoySpacing)
            {
                sites.Add(new Vector2(corridor.xMax - settings.BuoyInset, z));
                if (Mathf.Abs(z - airlock.y) > settings.BuoyGap)
                {
                    sites.Add(new Vector2(corridor.xMin + settings.BuoyInset, z));
                }
            }
            return sites;
        }
    }
}
