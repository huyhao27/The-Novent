using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>What the animals of one space share to move around in it.</summary>
    public sealed class CreatureNavigation
    {
        private readonly MapSolid _airlock;

        public CreatureNavigation(IMapGeometry geometry, NavigationSettings settings, Vector2? airlock = null, float emberRadius = 0f)
        {
            World = geometry;
            Geometry = geometry;
            if (airlock.HasValue && emberRadius > 0f)
            {
                _airlock = MapSolid.Circle("CreatureAirlock", "Airlock", airlock.Value, emberRadius, 0f);
                var solids = new List<MapSolid>(geometry.Solids) { _airlock };
                Geometry = new MapGeometry(solids, geometry.Bounds, (geometry as MapGeometry)?.Boundary);
            }
            Settings = settings;
            Water = new OpenWater(Geometry);
            Finder = new PathFinder(Geometry, Water, settings);
        }

        public IMapGeometry World { get; }

        public bool IsInsideAirlock(Vector2 point, float radius)
        {
            var limit = (_airlock?.Radius ?? 0f) + radius;
            return _airlock != null && (point - _airlock.Center).sqrMagnitude < limit * limit;
        }

        public Vector2 OutsideAirlock(Vector2 point, CreatureBody body)
        {
            var clearance = body.Radius + Settings.PointArrival;
            if (!IsInsideAirlock(point, clearance))
            {
                return point;
            }
            var offset = point - _airlock.Center;
            if (offset == Vector2.zero)
            {
                offset = body.Position - _airlock.Center;
            }
            var direction = offset == Vector2.zero ? body.Facing : offset.normalized;
            return _airlock.Center + direction * (_airlock.Radius + clearance);
        }

        public IMapGeometry Geometry { get; }

        public NavigationSettings Settings { get; }

        public OpenWater Water { get; }

        public PathFinder Finder { get; }
    }
}
