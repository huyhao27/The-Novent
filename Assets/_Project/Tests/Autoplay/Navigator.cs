using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>Ways through one space. Survey floods the map from one place, then distances and paths from there are cheap.</summary>
    internal sealed class Navigator
    {
        // Wider than the body, so following the path does not scrape along wrecks.
        private const float Clearance = 0.6f;
        private const float HoleCell = 4f;

        // The bot has no Oxy to work farther out; a smaller map is a faster one. The room past that is for prey that
        // flees outward once the near rim has been emptied by earlier trips of the day.
        private const float FarthestX = 200f;

        private const float RoomClearance = 0.42f;
        private const float SamePlaceRange = 0.2f;

        private readonly GridPathfinder _ways;
        private Vector2 _surveyedFrom;
        private bool _isOpen;

        public Navigator(MapScene scene)
        {
            var cell = scene.Geometry.Bounds.width > 100f ? 1f : 0.25f;
            _ways = new GridPathfinder(Playable(scene), cell > 0.5f ? Clearance : 0.5f, cell);
        }

        public Navigator(IMapGeometry room)
        {
            // The grid keeps clear of solids only, so the room's edge is moved in by the body.
            var bounds = room.Bounds;
            var inner = Rect.MinMaxRect(bounds.xMin + RoomClearance, bounds.yMin + RoomClearance,
                bounds.xMax - RoomClearance, bounds.yMax - RoomClearance);
            _ways = new GridPathfinder(new MapGeometry(room.Solids, inner), RoomClearance, 0.25f);
        }

        /// <summary>False when the place is walled in.</summary>
        public bool Survey(Vector2 from)
        {
            // Flooding the belt is the slow part of the whole run; the last one still holds nearby.
            if (_isOpen && Vector2.Distance(from, _surveyedFrom) < SamePlaceRange)
            {
                return true;
            }
            _surveyedFrom = from;
            _isOpen = _ways.SetTarget(from);
            return _isOpen;
        }

        public float DistanceTo(Vector2 target)
        {
            return _ways.DistanceFrom(target);
        }

        /// <summary>From the surveyed place to the target. False when there is no way.</summary>
        public bool TryGetPath(Vector2 target, List<Vector2> path)
        {
            if (!_ways.TryGetPath(target, path))
            {
                return false;
            }
            path.Reverse();
            path.Add(target);
            return true;
        }

        // The open belt has a current outside its shore: ways are only looked for inside.
        private static IMapGeometry Playable(MapScene scene)
        {
            if (scene.Outline.Count == 0)
            {
                return scene.Geometry;
            }
            var solids = new List<MapSolid>(scene.Geometry.Solids);
            foreach (var hole in scene.Holes)
            {
                AddHole(new MapOutline(hole), solids);
            }
            var bounds = scene.Geometry.Bounds;
            bounds.xMax = Mathf.Min(bounds.xMax, FarthestX);
            return new MapGeometry(solids, bounds, new MapOutline(scene.Outline));
        }

        private static void AddHole(MapOutline hole, List<MapSolid> solids)
        {
            for (var x = (float)hole.MinX; x < hole.MaxX; x += HoleCell)
            {
                for (var z = (float)hole.MinZ; z < hole.MaxZ; z += HoleCell)
                {
                    var center = new Vector2(x + HoleCell / 2f, z + HoleCell / 2f);
                    if (hole.Contains(center))
                    {
                        solids.Add(MapSolid.Box("hole", "Hole", center, Vector2.one * HoleCell, 0f, 0f));
                    }
                }
            }
        }
    }
}
