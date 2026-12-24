using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>One playable space of the trip, built from the seed. Mutable parts change only through the map service.</summary>
    public sealed class MapScene
    {
        public string Id { get; set; }

        public IMapGeometry Geometry { get; set; }

        public Vector2 Spawn { get; set; }

        public float SpawnFacingDegrees { get; set; }

        /// <summary>Safe corridor by the station where a trip ends; null in Cinder.</summary>
        public Rect? ReturnArea { get; set; }

        /// <summary>Shape of the playable area for the map screen; empty = Geometry.Bounds.</summary>
        public IReadOnlyList<Vector2> Outline { get; set; } = Array.Empty<Vector2>();

        public IReadOnlyList<MapZone> Zones { get; set; } = Array.Empty<MapZone>();

        public IReadOnlyList<MapNode> Nodes { get; set; } = Array.Empty<MapNode>();

        public IReadOnlyList<OxygenCachePoint> Caches { get; set; } = Array.Empty<OxygenCachePoint>();

        public IReadOnlyList<BeaconPoint> Beacons { get; set; } = Array.Empty<BeaconPoint>();

        public IReadOnlyList<MapPortal> Portals { get; set; } = Array.Empty<MapPortal>();

        /// <summary>Door solids by id; open = IsBlocking false.</summary>
        public IReadOnlyList<MapSolid> Doors { get; set; } = Array.Empty<MapSolid>();

        public IReadOnlyList<HazardSite> Hazards { get; set; } = Array.Empty<HazardSite>();

        public IReadOnlyList<CreatureSite> Creatures { get; set; } = Array.Empty<CreatureSite>();

        public IReadOnlyList<MapMark> Marks { get; set; } = Array.Empty<MapMark>();
    }
}
