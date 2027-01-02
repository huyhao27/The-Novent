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

        /// <summary>Where the crew appears on entering now: the airlock at first, Cinder's entrance after leaving Cinder.</summary>
        public Vector2 Spawn { get; set; }

        public float SpawnFacingDegrees { get; set; }

        /// <summary>The station's airlock, what distance from the station is measured from; null in Cinder.</summary>
        public Vector2? AirlockPoint { get; set; }

        /// <summary>Airlock clearance for free Driftlife, u; zero where there is no exclusion.</summary>
        public float CreatureEmberRadius { get; set; }

        /// <summary>Safe corridor by the station where a trip ends; null in Cinder.</summary>
        public Rect? ReturnArea { get; set; }

        /// <summary>Shape of the playable area for the map screen; empty = Geometry.Bounds.</summary>
        public IReadOnlyList<Vector2> Outline { get; set; } = Array.Empty<Vector2>();

        /// <summary>Solid masses inside the outline (wreck banks), for the map screen. Their rims are in Geometry.</summary>
        public IReadOnlyList<IReadOnlyList<Vector2>> Holes { get; set; } = Array.Empty<IReadOnlyList<Vector2>>();

        /// <summary>A depth made of several separate areas has one zone per area, with the same id.</summary>
        public IReadOnlyList<MapZone> Zones { get; set; } = Array.Empty<MapZone>();

        public IReadOnlyList<MapNode> Nodes { get; set; } = Array.Empty<MapNode>();

        public IReadOnlyList<OxygenCachePoint> Caches { get; set; } = Array.Empty<OxygenCachePoint>();

        public IReadOnlyList<BeaconPoint> Beacons { get; set; } = Array.Empty<BeaconPoint>();

        public IReadOnlyList<MapPortal> Portals { get; set; } = Array.Empty<MapPortal>();

        /// <summary>Door solids by id; open = IsBlocking false.</summary>
        public IReadOnlyList<MapSolid> Doors { get; set; } = Array.Empty<MapSolid>();

        public IReadOnlyList<DoorSocket> Sockets { get; set; } = Array.Empty<DoorSocket>();

        public IReadOnlyList<HazardSite> Hazards { get; set; } = Array.Empty<HazardSite>();

        public IReadOnlyList<CreatureSite> Creatures { get; set; } = Array.Empty<CreatureSite>();

        public IReadOnlyList<MapMark> Marks { get; set; } = Array.Empty<MapMark>();
    }
}
