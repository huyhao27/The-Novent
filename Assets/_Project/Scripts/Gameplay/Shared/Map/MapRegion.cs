using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A named region of the belt; the map names it once someone has been inside.</summary>
    public sealed class MapRegion
    {
        private readonly IReadOnlyList<MapOutline> _rings;

        /// <param name="id">Id of the region's name mark.</param>
        public MapRegion(string id, IReadOnlyList<MapOutline> rings)
        {
            Id = id;
            _rings = rings;
        }

        public string Id { get; }

        public bool Contains(Vector2 point)
        {
            for (var i = 0; i < _rings.Count; i++)
            {
                if (_rings[i].Contains(point))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
