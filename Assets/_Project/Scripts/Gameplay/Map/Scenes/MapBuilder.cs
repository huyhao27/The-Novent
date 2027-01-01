using System;
using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Map.Generation;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Map.Scenes
{
    /// <summary>
    /// Builds a trip's spaces from the map files, the tables and a seed. Same input, same map, on every machine.
    /// Reading the files once and keeping the builder saves that work on later trips.
    /// </summary>
    public sealed class MapBuilder
    {
        public const string EnterPortalId = "cinder-enter";
        public const string ExitPortalId = "cinder-exit";

        /// <summary>Id of the post beside a door is this and the door's id.</summary>
        public const string SocketPrefix = "CINDER:SOCKET-";

        /// <summary>The remains of the boss, once it is down.</summary>
        public const string BossLootNodeId = NodeFactory.BossLootId;

        // A fifth of a second and more between neighbours, without a pattern along the list.
        private const double HazardPhaseStep = 0.37;
        // The remains wait beside the core, clear of its collider.
        private const double BossRemainsOffset = 2.5;

        private readonly MapData _data;
        private readonly BeltGenerator _generator;
        private readonly NodeFactory _nodes;

        /// <summary>Throws FormatException naming the field when a map file lacks something.</summary>
        public MapBuilder(IContentFiles files, IContentDatabase content)
        {
            _data = MapDataReader.Read(files, content);
            _generator = new BeltGenerator(_data.Belt);
            _nodes = new NodeFactory(content);
            Sockets = new PowerSocketRules(content);
        }

        /// <summary>A beacon becomes known when a flyer comes this close, u.</summary>
        public float BeaconDiscoveryRadius => (float)_data.BeaconDiscoveryRadius;

        /// <summary>Reach for using a cache, u.</summary>
        public float PickupRadius => (float)_data.PickupRadius;

        public float RevealRadius => (float)_data.RevealRadius;

        /// <summary>The named regions of the belt.</summary>
        public IReadOnlyList<MapRegion> Regions => _data.Regions;

        public PowerSocketRules Sockets { get; }

        public int CacheUseLimit => _data.Belt.CacheUseLimit;

        /// <summary>Where the crew stands after coming back out of Cinder.</summary>
        public Vector2 CinderReturn => _data.Belt.CinderReturn.ToVector();

        public float CinderReturnFacingDegrees => (float)_data.Belt.CinderReturnFacingDegrees;

        /// <summary>The outer belt. Falls back to the hand-checked map when the seed does not work out.</summary>
        public MapScene BuildBelt(uint seed, DayPhase phase)
        {
            BeltPlan plan = _generator.Generate(seed, PhaseIdOf(phase));
            return plan == null ? BuildExample(seed, phase) : ToScene(plan, seed);
        }

        /// <summary>The first trip's authored finds, from FirstTripNode: enough for the mooring in one trip.</summary>
        public void PlaceFirstTripNodes(MapScene belt)
        {
            belt.Nodes = _nodes.PlaceAuthored(belt.Nodes);
        }

        /// <summary>The hand-checked map with Driftlife scattered by the seed.</summary>
        public MapScene BuildExample(uint seed, DayPhase phase)
        {
            return ToScene(ExamplePlan.Build(_data.Belt, seed, PhaseIdOf(phase)), seed);
        }

        /// <param name="isHome">Whether an item is already in the station; one-time finds are then left out.</param>
        public MapScene BuildCinder(uint seed, Func<string, bool> isHome)
        {
            CinderData cinder = _data.Cinder;
            List<MapSolid> doors = cinder.Doors.ConvertAll(door => door.ToSolid());
            List<MapSolid> solids = cinder.Solids.ConvertAll(solid => solid.ToSolid());
            solids.AddRange(doors);
            return new MapScene
            {
                Id = SceneIds.Cinder,
                Geometry = new MapGeometry(solids, cinder.Bounds.ToRect()),
                Spawn = cinder.PlayerStart.ToVector(),
                Zones = cinder.Zones.ConvertAll(zone => new MapZone(zone.Id, zone.Name, Corners(zone.Area))),
                Nodes = _nodes.CreateCinderBoxes(seed, cinder.Props, isHome),
                Beacons = cinder.Beacons.ConvertAll(beacon =>
                    new BeaconPoint(beacon.Id, beacon.Position.ToVector(), beacon.DoorId) { IsActive = beacon.DoorId == null }),
                Portals = new[] { new MapPortal(ExitPortalId, SceneIds.Belt, cinder.Exit.ToRect(), (float)cinder.ExitSeconds) },
                Doors = doors,
                Sockets = SocketsOf(doors, solids),
                Hazards = cinder.Hazards.ConvertAll(hazard => ToSite(hazard, hazard.PhaseOffset)),
                Marks = cinder.Props.FindAll(prop => !NodeFactory.IsCinderBox(prop.Id)).ConvertAll(prop =>
                    new MapMark(prop.Id, prop.Kind, prop.Position.ToVector(), Vector2.zero, 0f, 0f))
            };
        }

        /// <summary>The boss room's box and the boss's remains, which appear where it fell.</summary>
        public IReadOnlyList<MapNode> BuildBossLoot(uint seed, Vector2 position, Func<string, bool> isHome)
        {
            return _nodes.CreateBossLoot(
                seed, NodeFactory.BossBox(_data.Cinder), new MapPoint(position.x, position.y), true, isHome);
        }

        /// <summary>The same when the boss fell on an earlier trip: only the core is left of it, until it is home.</summary>
        public IReadOnlyList<MapNode> BuildLeftBossLoot(uint seed, Func<string, bool> isHome)
        {
            MapPoint core = _data.Cinder.Prop("CORE").Position;
            return _nodes.CreateBossLoot(
                seed, NodeFactory.BossBox(_data.Cinder), new MapPoint(core.X - BossRemainsOffset, core.Z), false, isHome);
        }

        private static IReadOnlyList<DoorSocket> SocketsOf(List<MapSolid> doors, List<MapSolid> solids)
        {
            var sockets = new List<DoorSocket>();
            foreach (MapSolid door in doors)
            {
                MapSolid post = solids.Find(solid => solid.Id == SocketPrefix + door.Id);
                if (post != null)
                {
                    sockets.Add(new DoorSocket(door.Id, post.Center));
                }
            }

            return sockets;
        }

        internal RimData Rim => _data.Belt.Rim;

        internal MapOutline Shore => _data.Belt.Outline;

        private static string PhaseIdOf(DayPhase phase)
        {
            return phase switch
            {
                DayPhase.Morning => "Morning",
                DayPhase.Afternoon => "Afternoon",
                _ => "NightExpedition"
            };
        }

        private MapScene ToScene(BeltPlan plan, uint seed)
        {
            BeltData belt = _data.Belt;
            var solids = new List<SolidData>(belt.Fixtures);
            solids.AddRange(plan.Solids);
            var zones = new List<MapZone>();
            foreach (DepthArea area in belt.DepthAreas)
            {
                zones.AddRange(area.Rings.ConvertAll(ring => new MapZone(area.Depth, null, ring.ToPoints())));
            }

            var hazards = new List<HazardSite>();
            for (int i = 0; i < plan.Hazards.Count; i++)
            {
                hazards.Add(ToSite(plan.Hazards[i], i * HazardPhaseStep % 1));
            }

            return new MapScene
            {
                Id = SceneIds.Belt,
                Geometry = new MapGeometry(solids.ConvertAll(solid => solid.ToSolid()), belt.Bounds.ToRect()),
                Spawn = belt.PlayerStart.ToVector(),
                AirlockPoint = belt.PlayerStart.ToVector(),
                SpawnFacingDegrees = (float)belt.PlayerFacingDegrees,
                ReturnArea = belt.Corridor.ToRect(),
                Outline = belt.Outline.ToPoints(),
                Holes = belt.Holes.ConvertAll(hole => hole.ToPoints()),
                Zones = zones,
                Nodes = _nodes.CreateBelt(seed, plan.Nodes),
                Caches = plan.Caches.ConvertAll(cache => new OxygenCachePoint(
                    cache.Id, cache.Position.ToVector(), (float)belt.CacheAmount, (float)belt.CacheHoldSeconds)),
                Beacons = plan.Beacons.ConvertAll(beacon =>
                    new BeaconPoint(beacon.Id, beacon.Position.ToVector(), null) { IsActive = true }),
                Portals = new[]
                {
                    new MapPortal(EnterPortalId, SceneIds.Cinder, belt.CinderEntrance.ToRect(), (float)belt.CinderEnterSeconds)
                },
                Hazards = hazards,
                Creatures = plan.Creatures.ConvertAll(group =>
                    new CreatureSite(group.Id, group.ContentId, group.Position.ToVector(), group.Count)),
                Marks = Marks(plan)
            };
        }

        private List<MapMark> Marks(BeltPlan plan)
        {
            List<MapMark> marks = _data.Belt.Places.ConvertAll(place =>
            {
                string kind = place.PocketId == null ? place.Kind
                    : plan.OpenPockets.Contains(place.PocketId) ? "PocketOpen" : "PocketClosed";
                var center = new MapPoint((place.From.X + place.To.X) / 2, (place.From.Z + place.To.Z) / 2);
                // A long place is measured from its middle, so the radius grows by half its length.
                double radius = place.DiscoveryRadius > 0 ? place.DiscoveryRadius + center.DistanceTo(place.To) : 0;
                return new MapMark(place.Id, kind, center.ToVector(), Vector2.zero, 0f, 0f, place.Name, place.Note,
                    (float)radius, place.From.ToVector(), place.To.ToVector());
            });
            marks.AddRange(plan.Sights.ConvertAll(sight => new MapMark(
                sight.Id,
                sight.Look.Kind,
                sight.Position.ToVector(),
                sight.Look.Size.ToVector(),
                (float)sight.Look.RotationDegrees,
                (float)sight.Look.Height)));
            return marks;
        }

        private static HazardSite ToSite(HazardData hazard, double phaseOffset)
        {
            return new HazardSite(
                hazard.Id, hazard.ProfileId, hazard.Start.ToVector(), hazard.End.ToVector(), (float)phaseOffset);
        }

        private static Vector2[] Corners(MapArea area)
        {
            return new[]
            {
                area.Min.ToVector(),
                new MapPoint(area.Max.X, area.Min.Z).ToVector(),
                area.Max.ToVector(),
                new MapPoint(area.Min.X, area.Max.Z).ToVector()
            };
        }
    }
}
