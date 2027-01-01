using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The station built from its layout: what the walker collides with and what the gray-box draws are
    /// the same solids, so they cannot drift apart.
    /// </summary>
    public sealed class StationPlan
    {
        private const float BoundsMargin = 1f;

        // Shorter leftovers beside an opening are slivers, not walls.
        private const float MinWallLength = 0.05f;

        // Step of the "does this wall hide a floor" check, in u.
        private const float ViewStep = 0.25f;

        private readonly StationLayoutSettings _settings;
        private readonly List<StationSpace> _spaces = new();
        private readonly Dictionary<string, StationSpace> _byId = new();
        private readonly List<StationSpot> _spots = new();
        private readonly List<StationResident> _residents = new();
        private readonly List<Vector2> _covered = new();

        public StationPlan(StationLayoutSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            foreach (var plan in settings.Spaces)
            {
                var space = new StationSpace(plan, new SpaceOutline(plan), IsRoom(plan.Id) ? RoomRim.Of(plan, settings) : null);
                _spaces.Add(space);
                _byId.Add(plan.Id, space);
            }

            var solids = new List<MapSolid>();
            foreach (var space in _spaces)
            {
                BuildWalls(space);
                solids.AddRange(space.Walls);
            }
            foreach (var item in settings.Furniture)
            {
                AddFurniture(item, solids);
            }
            foreach (var spot in settings.Spots)
            {
                _spots.Add(new StationSpot(Space(spot.RoomId).Id, spot.Position, spot.Door));
            }
            foreach (var resident in settings.Residents)
            {
                var person = new StationResident(resident, settings.ResidentRadius);
                _residents.Add(person);
                solids.Add(person.PostBlock);
                solids.Add(person.BunkBlock);
            }
            Geometry = new MapGeometry(solids, Bounds());
        }

        public IReadOnlyList<StationSpace> Spaces => _spaces;

        public IReadOnlyList<StationSpot> Spots => _spots;

        public IMapGeometry Geometry { get; }

        public float WallHeight => _settings.WallHeight;

        public float InteractRange => _settings.InteractRange;

        public IReadOnlyList<StationResident> Residents => _residents;

        /// <summary>The room a person works in, or null for somebody unknown.</summary>
        public string RoomOfWork(string residentId)
        {
            foreach (var resident in _residents)
            {
                if (resident.Plan.Id == residentId)
                {
                    return resident.Plan.RoomId;
                }
            }
            return null;
        }

        public IReadOnlyList<SteamPlan> Steam => _settings.Steam;

        /// <summary>Throws naming the id when the layout refers to a space it does not have.</summary>
        public StationSpace Space(string id)
        {
            return id != null && _byId.TryGetValue(id, out var space)
                ? space
                : throw new ArgumentException($"The station layout has no space '{id}'.", nameof(id));
        }

        public StationPose Spawn(StationSpawn spawn)
        {
            foreach (var plan in _settings.Spawns)
            {
                if (plan.Spawn == spawn)
                {
                    return new StationPose(plan.Position, plan.Facing.normalized);
                }
            }
            throw new ArgumentException($"The station layout has no spawn '{spawn}'.", nameof(spawn));
        }

        /// <summary>The room whose walls a position is within, or null in the hub, a corridor or outside.</summary>
        public string RoomAt(Vector2 position)
        {
            foreach (var spot in _spots)
            {
                if (_byId[spot.RoomId].Rim.Contains(position))
                {
                    return spot.RoomId;
                }
            }
            return null;
        }

        public bool IsOnFloor(Vector2 position)
        {
            foreach (var space in _spaces)
            {
                if (space.Outline.Contains(position))
                {
                    return true;
                }
            }
            return false;
        }

        // Corridors are only ways: no roof, no light and no state of their own.
        private bool IsRoom(string spaceId)
        {
            return spaceId == StationLayoutSettings.Hub || Array.Exists(_settings.Spots, spot => spot.RoomId == spaceId);
        }

        private void BuildWalls(StationSpace space)
        {
            var points = space.Outline.Points;
            for (var i = 0; i < points.Length; i++)
            {
                var from = points[i];
                var to = points[(i + 1) % points.Length];
                var along = (to - from).normalized;
                var outward = new Vector2(along.y, -along.x);
                // Outer faces meet at the corners only when each wall is a little longer than its floor edge.
                var before = CornerReach(points[(i + points.Length - 1) % points.Length], from, to);
                var after = CornerReach(from, to, points[(i + 2) % points.Length]);
                from -= along * before;
                to += along * after;
                var middle = outward * (_settings.WallThickness * 0.5f);
                FindCovered(space, from + middle, to + middle);

                var length = Vector2.Distance(from, to);
                var start = 0f;
                foreach (var part in _covered)
                {
                    AddWall(space, i, from + middle, along, start, part.x * length);
                    space.Openings.Add(new StationOpening(from + along * (part.x * length), from + along * (part.y * length)));
                    start = part.y * length;
                }
                AddWall(space, i, from + middle, along, start, length);
            }
        }

        private float CornerReach(Vector2 previous, Vector2 corner, Vector2 next)
        {
            var turn = Vector2.Angle(corner - previous, next - corner);
            return _settings.WallThickness * Mathf.Tan(turn * 0.5f * Mathf.Deg2Rad);
        }

        /// <summary>Fills _covered with the merged parts of a wall line that run over another floor, in order.</summary>
        private void FindCovered(StationSpace space, Vector2 from, Vector2 to)
        {
            _covered.Clear();
            foreach (var other in _spaces)
            {
                if (other != space && other.Outline.TryClip(from, to, out var enter, out var leave))
                {
                    _covered.Add(new Vector2(enter, leave));
                }
            }
            _covered.Sort((a, b) => a.x.CompareTo(b.x));
            for (var i = _covered.Count - 1; i > 0; i--)
            {
                if (_covered[i].x <= _covered[i - 1].y)
                {
                    _covered[i - 1] = new Vector2(_covered[i - 1].x, Mathf.Max(_covered[i - 1].y, _covered[i].y));
                    _covered.RemoveAt(i);
                }
            }
        }

        private void AddWall(StationSpace space, int edge, Vector2 origin, Vector2 along, float start, float end)
        {
            var length = end - start;
            if (length < MinWallLength)
            {
                return;
            }
            var from = origin + along * start;
            var to = origin + along * end;
            var height = HidesFloor(from, to) ? _settings.LowWallHeight : _settings.WallHeight;
            space.Walls.Add(MapSolid.Box($"{space.Id}:wall-{edge}-{space.Walls.Count}", FurnitureKinds.Wall, (from + to) * 0.5f,
                new Vector2(length, _settings.WallThickness), Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg, height));
        }

        // At a 45 degree pitch a wall hides as much ground behind it as it is high.
        private bool HidesFloor(Vector2 from, Vector2 to)
        {
            var steps = Mathf.CeilToInt(Vector2.Distance(from, to) / ViewStep);
            var clear = _settings.WallThickness * 0.5f;
            for (var i = 0; i <= steps; i++)
            {
                var foot = Vector2.Lerp(from, to, (float)i / steps);
                for (var behind = clear + ViewStep; behind <= clear + _settings.WallHeight; behind += ViewStep)
                {
                    if (IsOnFloor(foot + IsoView.PlaneAway * behind))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void AddFurniture(FurniturePlan item, List<MapSolid> solids)
        {
            var space = Space(item.SpaceId);
            var id = $"{item.SpaceId}:{item.Id}";
            var solid = item.IsRound
                ? MapSolid.Circle(id, item.Kind, item.Position, item.Size.x * 0.5f, item.Height)
                : MapSolid.Box(id, item.Kind, item.Position, item.Size, item.RotationDegrees, item.Height);
            space.Furniture.Add(new StationFurniture(solid, item.Show));
            if (item.IsBlocking)
            {
                solids.Add(solid);
            }
        }

        private Rect Bounds()
        {
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            foreach (var space in _spaces)
            {
                foreach (var point in space.Outline.Points)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            var margin = Vector2.one * (BoundsMargin + _settings.WallThickness);
            return Rect.MinMaxRect(min.x - margin.x, min.y - margin.y, max.x + margin.x, max.y + margin.y);
        }
    }
}
