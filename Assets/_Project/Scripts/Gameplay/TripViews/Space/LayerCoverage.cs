using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How much of the picture one background layer covers, by place in the belt. Shares are 0–1.</summary>
    public sealed class LayerCoverage
    {
        private readonly List<(float MaxX, float Share)> _areas;
        private readonly float _mooring;

        public LayerCoverage(List<(float MaxX, float Share)> areas, float mooring)
        {
            _areas = areas;
            _mooring = mooring;
            Max = mooring;
            foreach (var (_, share) in areas)
            {
                Max = Mathf.Max(Max, share);
            }
        }

        /// <summary>0 when the map leaves the layer to the settings.</summary>
        public float Max { get; }

        public float At(Vector2 place, bool isMooring)
        {
            if (isMooring)
            {
                return _mooring;
            }

            var area = AreaAt(place.x);
            return area < 0 ? 0f : _areas[area].Share;
        }

        /// <summary>Number of the depth column, counted from Ember; -1 without any.</summary>
        public int AreaAt(float x)
        {
            for (var i = 0; i < _areas.Count; i++)
            {
                if (x < _areas[i].MaxX)
                {
                    return i;
                }
            }

            return _areas.Count - 1;
        }
    }
}
