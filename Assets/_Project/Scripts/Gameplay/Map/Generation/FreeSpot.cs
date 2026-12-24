using System.Collections.Generic;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>A reachable place on the map where a node, a group or a beacon fits.</summary>
    internal sealed class FreeSpot
    {
        public FreeSpot(string id, MapPoint position, List<string> habitatTags)
        {
            Id = id;
            Position = position;
            HabitatTags = habitatTags;
        }

        public string Id { get; }

        public MapPoint Position { get; }

        public List<string> HabitatTags { get; }
    }
}
