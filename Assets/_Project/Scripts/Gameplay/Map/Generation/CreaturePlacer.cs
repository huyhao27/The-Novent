using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// Spreads the Driftlife groups: a harmless one at the airlock, then per depth along the main routes, so a trip
    /// always meets some, then on the free spots farthest from each other. The order of the random draws is part of
    /// the result.
    /// </summary>
    internal sealed class CreaturePlacer
    {
        private const string GlowCavern = "NG-8";
        private const string GlowCavernSpecies = "DL-G05";
        private const string OpenHabitat = "SmallDebris";
        private const string StationSpecies = "DL-G01";
        private const double StopDistance = 3;

        // Groups along a route may sit closer than the spacing of the points they were rolled at.
        private const double RouteSpacingShare = 0.6;

        private const int StationTries = 200;
        private const int RouteTries = 12;
        private const int ShiftTries = 16;
        private const int FillTries = 4000;
        private static readonly (double Min, double Max) s_shift = (1, 4);
        private static readonly List<string> s_openHabitats = new() { OpenHabitat };

        private readonly BeltData _belt;
        private readonly SpawnSettings _spawns;
        private readonly CreaturePlacementRules _rules;
        private readonly Mulberry32 _random;
        private readonly BeltLayout _layout;
        private readonly string _phaseId;
        private readonly List<CellSpots> _cells;
        private readonly BeltPlan _plan;

        public CreaturePlacer(
            BeltData belt, Mulberry32 random, BeltLayout layout, string phaseId, List<CellSpots> cells, BeltPlan plan)
        {
            _belt = belt;
            _spawns = belt.Spawns;
            _rules = belt.Spawns.CreaturePlacement;
            _random = random;
            _layout = layout;
            _phaseId = phaseId;
            _cells = cells;
            _plan = plan;
        }

        /// <summary>False when no group found room at the airlock; the layout is then tried again.</summary>
        public bool Place()
        {
            PlaceStationGroups(_belt, _plan, _random, _random, HasRoom);
            if (_plan.Creatures.Count == 0)
            {
                return false;
            }

            foreach (DepthRules rules in _spawns.Depths)
            {
                PlaceDepth(rules);
            }

            ThinNearStation();
            MakeIdsUnique();
            return true;
        }

        /// <summary>The groups in front of the airlock. Places come from one stream, sizes from another.</summary>
        internal static void PlaceStationGroups(
            BeltData belt, BeltPlan plan, Mulberry32 places, Mulberry32 sizes, Predicate<MapPoint> hasRoom)
        {
            CreaturePlacementRules rules = belt.Spawns.CreaturePlacement;
            foreach ((string speciesId, int count) in rules.StationGroups)
            {
                int placed = 0;
                for (int i = 0; placed < count && i < StationTries; i++)
                {
                    double angle = places.Range(-1, 1) * rules.StationFanDegrees * (Math.PI / 180);
                    double distance = places.Range(rules.StationDistance.Min, rules.StationDistance.Max);
                    var position = new MapPoint(
                        belt.PlayerStart.X + Math.Cos(angle) * distance, belt.PlayerStart.Z + Math.Sin(angle) * distance);
                    if (hasRoom(position))
                    {
                        placed++;
                        (int min, int max) = belt.Spawns.GroupSizes[speciesId];
                        plan.Creatures.Add(new PlacedPoint($"EMBER:C{placed}", speciesId, position, null, sizes.Between(min, max)));
                    }
                }
            }
        }

        /// <summary>
        /// Fewer groups the closer to the station. It runs after everything is placed and draws from each group's own
        /// position, so the rest of the map stays as it was.
        /// </summary>
        private void ThinNearStation()
        {
            var kept = new List<PlacedPoint>();
            foreach (PlacedPoint group in _plan.Creatures.OrderBy(group => group.Position.DistanceTo(_belt.PlayerStart)))
            {
                double distance = group.Position.DistanceTo(_belt.PlayerStart);
                if (distance < _rules.EmberRadius)
                {
                    if (group.ContentId == StationSpecies && kept.Count < _rules.EmberGroupMax)
                    {
                        kept.Add(new PlacedPoint(group.Id, group.ContentId, group.Position, group.Scope,
                            Math.Min(group.Count, _rules.EmberGroupSize)));
                    }
                }
                else if (group.Id.StartsWith("EMBER:", StringComparison.Ordinal)
                    || _belt.DepthAt(group.Position.X, group.Position.Z) != "Near"
                    || OwnRoll(group.Position) < (distance - _rules.EmberRadius) / (_rules.FullDistance - _rules.EmberRadius))
                {
                    kept.Add(group);
                }
            }

            _plan.Creatures.Clear();
            _plan.Creatures.AddRange(kept);
        }

        private static double OwnRoll(MapPoint point)
        {
            uint seed = unchecked((uint)(((int)Math.Floor(point.X * 100 + 0.5) * 73856093)
                ^ ((int)Math.Floor(point.Z * 100 + 0.5) * 19349663)));
            return new Mulberry32(seed).Next();
        }

        private void PlaceDepth(DepthRules rules)
        {
            var free = new List<FreeSpot>();
            foreach (CellSpots cell in _cells)
            {
                if (cell.Cell.Depth == rules.Depth)
                {
                    free.AddRange(cell.Creatures.FindAll(spot => _plan.IsAwayFromStops(spot.Position, StopDistance)));
                }
            }

            int spotCount = free.Count;
            free = free.ConvertAll(ShiftToRoom);
            free.RemoveAll(spot => spot == null);
            List<SpawnRuleData> species = _spawns.Entries.FindAll(
                entry => entry.IsCreature && entry.DepthTags.Contains(rules.Depth) && entry.IsAllowedIn(_phaseId));
            int count = _random.RoundByChance(spotCount * _spawns.CreatureFillRatio * rules.Density);
            PocketData cavern = _belt.Pockets.Find(pocket => pocket.Id == GlowCavern);
            if (cavern != null && cavern.Depth == rules.Depth && _layout.OpenPockets.Contains(GlowCavern))
            {
                // The cavern's nest comes out of the depth's share.
                Add($"{GlowCavern}:C1", GlowCavernSpecies, cavern.Rooms[0].Center);
                count--;
            }

            count = PlaceAlongRoutes(rules.Depth, species, count);
            AddFreeSpots(rules.Depth, free, count);
            PlaceApart(free, species, count);
        }

        /// <summary>Returns how many groups of the depth's share are left.</summary>
        private int PlaceAlongRoutes(string depth, List<SpawnRuleData> species, int count)
        {
            List<SpawnRuleData> anywhere = species.FindAll(entry => entry.HabitatTags.TrueForAll(tag => tag == OpenHabitat));
            var stops = new List<(MapPoint Point, string Name)>();
            for (int i = 0; i < _belt.MainRoutes.Count; i++)
            {
                List<MapPoint> points = PointsAlong(_belt.MainRoutes[i], _rules.RouteSpacing, _random.Next());
                for (int k = 0; k < points.Count; k++)
                {
                    if (_belt.DepthAt(points[k].X, points[k].Z) == depth)
                    {
                        stops.Add((points[k], $"D{i + 1}-{k + 1}"));
                    }
                }
            }

            foreach ((MapPoint point, string name) in _random.Shuffled(stops))
            {
                if (count <= 0 || anywhere.Count == 0)
                {
                    break;
                }

                if (_random.Next() >= _rules.RouteFillRatio
                    || DistanceToGroups(point) < _rules.RouteSpacing * RouteSpacingShare)
                {
                    continue;
                }

                string speciesId = _random.PickWeighted(anywhere, entry => entry.Weight).ContentId;
                for (int i = 0; i < RouteTries; i++)
                {
                    MapPoint position = Around(point, _rules.RouteOffset);
                    if (IsFreePlace(position) && Suits(position, speciesId))
                    {
                        Add($"{name}:C", speciesId, position);
                        count--;
                        break;
                    }
                }
            }

            return count;
        }

        private void AddFreeSpots(string depth, List<FreeSpot> free, int wanted)
        {
            for (int i = 0; free.Count < wanted && i < FillTries; i++)
            {
                double x = _random.Range(_belt.Outline.MinX, _belt.Outline.MaxX);
                var position = new MapPoint(x, _random.Range(_belt.Outline.MinZ, _belt.Outline.MaxZ));
                if (_belt.DepthAt(position.X, position.Z) != depth || !IsFreePlace(position)
                    || DistanceToGroups(position) < _rules.MinSpacing
                    || free.Exists(spot => spot.Position.DistanceTo(position) < _rules.MinSpacing))
                {
                    continue;
                }

                (int column, int row) = CellOf(position);
                free.Add(new FreeSpot($"{column}-{row}:Q{i}", position, s_openHabitats));
            }
        }

        private void PlaceApart(List<FreeSpot> free, List<SpawnRuleData> species, int count)
        {
            while (count > 0 && species.Count > 0)
            {
                SpawnRuleData entry = _random.PickWeighted(species, candidate => candidate.Weight);
                List<FreeSpot> fitting = free.FindAll(
                    spot => entry.HabitatTags.TrueForAll(spot.HabitatTags.Contains) && Suits(spot.Position, entry.ContentId));
                if (fitting.Count == 0)
                {
                    species.Remove(entry);
                    continue;
                }

                FreeSpot chosen = _random.Pick(fitting);
                double distance = DistanceToGroups(chosen.Position);
                for (int i = 1; i < _rules.SpreadCandidates; i++)
                {
                    FreeSpot other = _random.Pick(fitting);
                    double otherDistance = DistanceToGroups(other.Position);
                    if (otherDistance > distance)
                    {
                        (chosen, distance) = (other, otherDistance);
                    }
                }

                free.Remove(chosen);
                Add(chosen.Id, entry.ContentId, chosen.Position);
                count--;
            }
        }

        private static List<MapPoint> PointsAlong(List<MapPoint> route, double spacing, double offset)
        {
            var points = new List<MapPoint>();
            double ahead = spacing * offset;
            for (int i = 1; i < route.Count; i++)
            {
                MapPoint from = route[i - 1];
                MapPoint to = route[i];
                double length = from.DistanceTo(to);
                for (; ahead < length; ahead += spacing)
                {
                    points.Add(new MapPoint(
                        from.X + (to.X - from.X) * ahead / length, from.Z + (to.Z - from.Z) * ahead / length));
                }

                ahead -= length;
            }

            return points;
        }

        /// <summary>The spot itself or a place close by with room for a group; null when there is none.</summary>
        private FreeSpot ShiftToRoom(FreeSpot spot)
        {
            MapPoint position = spot.Position;
            for (int i = 0; i < ShiftTries; i++)
            {
                if (HasRoom(position))
                {
                    return new FreeSpot(spot.Id, position, spot.HabitatTags);
                }

                position = Around(spot.Position, s_shift);
            }

            return null;
        }

        private MapPoint Around(MapPoint center, (double Min, double Max) span)
        {
            double angle = _random.Next() * Math.PI * 2;
            double distance = _random.Range(span.Min, span.Max);
            return new MapPoint(center.X + Math.Cos(angle) * distance, center.Z + Math.Sin(angle) * distance);
        }

        private bool HasRoom(MapPoint point)
        {
            return _belt.Outline.Contains(point.X, point.Z)
                && _belt.Outline.Nearest(point.X, point.Z, out _, out _) > _rules.ObstacleClearance
                && _layout.Obstacles.IsClear(point, _rules.ObstacleClearance)
                && _layout.Reach.CanReach(point);
        }

        private bool IsFreePlace(MapPoint point)
        {
            return HasRoom(point) && _plan.IsAwayFromStops(point, StopDistance)
                && point.DistanceTo(_belt.PlayerStart) >= _rules.StationDistance.Min;
        }

        private bool Suits(MapPoint point, string speciesId)
        {
            if (_rules.Attackers.Contains(speciesId) && point.DistanceTo(_belt.PlayerStart) < _rules.AttackerStationDistance)
            {
                return false;
            }

            string depth = _belt.DepthAt(point.X, point.Z);
            if (depth == null || !_spawns.Of(depth).MaxGroupsPerCell.TryGetValue(speciesId, out int limit))
            {
                return true;
            }

            (int, int) cell = CellOf(point);
            return _plan.Creatures.FindAll(group => group.ContentId == speciesId && CellOf(group.Position) == cell).Count < limit;
        }

        private double DistanceToGroups(MapPoint point)
        {
            double nearest = double.PositiveInfinity;
            foreach (PlacedPoint group in _plan.Creatures)
            {
                nearest = Math.Min(nearest, group.Position.DistanceTo(point));
            }

            return nearest;
        }

        private (int Column, int Row) CellOf(MapPoint point)
        {
            return ((int)Math.Floor(point.X / _belt.ChunkWidth), (int)Math.Floor((point.Z - _belt.GridOriginZ) / _belt.ChunkDepth));
        }

        private void Add(string id, string speciesId, MapPoint position)
        {
            (int min, int max) = _spawns.GroupSizes[speciesId];
            _plan.Creatures.Add(new PlacedPoint(id, speciesId, position, null, _random.Between(min, max)));
        }

        private void MakeIdsUnique()
        {
            var used = new HashSet<string>();
            for (int i = 0; i < _plan.Creatures.Count; i++)
            {
                PlacedPoint group = _plan.Creatures[i];
                string id = group.Id;
                while (!used.Add(id))
                {
                    id += "b";
                }

                if (id != group.Id)
                {
                    _plan.Creatures[i] = new PlacedPoint(id, group.ContentId, group.Position, group.Scope, group.Count);
                }
            }
        }
    }
}
