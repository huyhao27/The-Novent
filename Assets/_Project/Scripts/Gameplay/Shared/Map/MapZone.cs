using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A named area: a depth of the belt (Near, Mid, Far) or a room of Cinder.</summary>
    public sealed class MapZone
    {
        public MapZone(string id, string name, IReadOnlyList<Vector2> outline)
        {
            Id = id;
            Name = name;
            Outline = outline;
        }

        public string Id { get; }

        /// <summary>Name in the map content; null when it has none. Player text is under the key "map.zone.&lt;id&gt;".</summary>
        public string Name { get; }

        public IReadOnlyList<Vector2> Outline { get; }
    }
}
