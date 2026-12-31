using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// Second half of an attempt: beacons, hazards, caches, resource nodes, Driftlife and sights on the spots a flyer
    /// can reach. The order of the random draws is part of the result.
    /// </summary>
    internal sealed class BeltContentStage
    {
        // Room a node, group or beacon needs around it, u.
        private const double SpotRadius = 0.8;
        private const double PocketReach = 5;
        private const double BeaconReach = 2;
        private const double MouthMargin = 4;

        // Hand-made cells carry free spots without markers: two of their habitats, one spot in six for creatures.
        private const string HandMadeCellType = "OpenArea";
        private const int CreatureSpotStep = 6;

        // Extra ore keeps clear of the airlock and of other nodes, u.
        private const string OreNode = "SLV-102";
        private const double OreStationDistance = 8;
        private const double OreSpacing = 4;
        private static readonly List<string> s_handMadeHabitats = new() { "SmallDebris", "PoweredWreck" };

        // One beacon in Mid, one in the western part of Far, one at its far end. Columns count from 0.
        private static readonly (string Depth, int FirstColumn, int LastColumn)[] s_beaconBands =
        {
            ("Mid", 5, 11), ("Far", 0, 9), ("Far", 10, 11)
        };

        // The camera looks from the south-west: a sight is only seen when nothing stands on that side.
        private static readonly double[] s_sightSteps = { 0, 1.5, 3, 4.5 };
        private const double SightRadius = 1.5;
        private const double SightShoreDistance = 3;

        private readonly BeltData _belt;
        private readonly SpawnSettings _spawns;
        private readonly Mulberry32 _random;
        private readonly BeltLayout _layout;
        private readonly string _phaseId;
        private readonly BeltPlan _plan;
        private readonly List<CellSpots> _cells = new();
        private readonly List<int> _beaconColumns = new();

        public BeltContentStage(BeltData belt, Mulberry32 random, BeltLayout layout, string phaseId)
        {
            _belt = belt;
            _spawns = belt.Spawns;
            _random = random;
            _layout = layout;
            _phaseId = phaseId;
            _plan = new BeltPlan { Solids = layout.Obstacles.Added(), OpenPockets = layout.OpenPockets, Chunks = layout.Chunks };
        }

        /// <summary>Null when a beacon or a cache finds no place.</summary>
        public BeltPlan Build()
        {
            CollectSpots();
            if (!PlaceBeacons())
            {
                return null;
            }

            PlaceHazards();
            if (!PlaceCaches())
            {
                return null;
            }

            List<(PlacedPoint Node, string Depth)> rolled = RollNodes();
            // Day and night flocks draw a different number of times. What comes after them has its own stream, so ore
            // and sights stay the same the whole day.
            var after = new Mulberry32(SeedFrom(rolled, 7));
            if (!new CreaturePlacer(_belt, _random, _layout, _phaseId, _cells, _plan).Place())
            {
                return null;
            }

            MakeRoomForPocketRewards(rolled, after);
            _plan.Nodes.AddRange(_belt.Example.Nodes.FindAll(node => node.Scope != null && IsScopeOpen(node.Scope)));
            if (!TopUpRequiredNodes(rolled))
            {
                return null;
            }

            foreach ((PlacedPoint node, _) in rolled)
            {
                _plan.Nodes.Add(node);
            }

            PlaceSights(after);
            AddExtraOre(new Mulberry32(SeedFrom(rolled, 11)));
            return _plan;
        }

        private static string DepthOf(CellSpots cell)
        {
            return cell.Cell.Depth;
        }

        private bool IsScopeOpen(string scope)
        {
            bool isPocket = _belt.Pockets.Exists(pocket => pocket.Id == scope);
            return !isPocket || _layout.OpenPockets.Contains(scope);
        }

        private bool IsUsable(MapPoint point)
        {
            return _belt.Outline.Contains(point.X, point.Z) && _layout.Obstacles.IsClear(point, SpotRadius) && _layout.Reach.CanReach(point);
        }

        private void CollectSpots()
        {
            foreach (PlacedChunk chunk in _layout.Chunks)
            {
                _cells.Add(new CellSpots(chunk.Cell, chunk.Chunk.Type, chunk)
                {
                    Resources = MarkerSpots(chunk, "Resource"),
                    Creatures = MarkerSpots(chunk, "Creature"),
                    Beacons = MarkerSpots(chunk, "Beacon")
                });
            }

            foreach (BeltCell cell in _belt.Cells)
            {
                if (cell.FreeSpots.Count == 0)
                {
                    continue;
                }

                var spots = new CellSpots(cell, HandMadeCellType, null);
                int usable = 0;
                for (int i = 0; i < cell.FreeSpots.Count; i++)
                {
                    if (!IsUsable(cell.FreeSpots[i]))
                    {
                        continue;
                    }

                    var spot = new FreeSpot($"{cell.Name}:T{i + 1}", cell.FreeSpots[i], s_handMadeHabitats);
                    if (usable % 2 == 1)
                    {
                        spots.Resources.Add(spot);
                    }

                    if (usable % CreatureSpotStep == 0)
                    {
                        spots.Creatures.Add(spot);
                    }

                    usable++;
                }

                _cells.Add(spots);
            }
        }

        private List<FreeSpot> MarkerSpots(PlacedChunk chunk, string type)
        {
            var spots = new List<FreeSpot>();
            foreach (ChunkMarker marker in chunk.Chunk.Markers)
            {
                if (marker.Type != type)
                {
                    continue;
                }

                MapPoint position = chunk.ToMap(marker.Position);
                if (IsUsable(position))
                {
                    spots.Add(new FreeSpot($"{chunk.Cell.Name}:{marker.Name}", position, marker.HabitatTags));
                }
            }

            return spots;
        }

        private bool PlaceBeacons()
        {
            foreach ((string depth, int first, int last) in s_beaconBands)
            {
                List<CellSpots> cells = _cells.FindAll(cell =>
                    DepthOf(cell) == depth && cell.Cell.Column >= first && cell.Cell.Column <= last
                    && _beaconColumns.TrueForAll(column => Math.Abs(column - cell.Cell.Column) >= _spawns.BeaconColumnGap));
                List<(CellSpots Cell, FreeSpot Spot)> options = Pair(cells, cell => cell.Beacons);
                if (options.Count == 0)
                {
                    // Few chunks bring a beacon spot, and the shore cuts some of those off.
                    options = Pair(cells, cell => cell.Resources);
                }

                if (options.Count == 0)
                {
                    return false;
                }

                (CellSpots chosen, FreeSpot spot) = _random.Pick(options);
                _plan.Beacons.Add(new PlacedPoint($"BC-{_plan.Beacons.Count + 1}", null, spot.Position));
                _beaconColumns.Add(chosen.Cell.Column);
            }

            return true;
        }

        private static List<(CellSpots, FreeSpot)> Pair(List<CellSpots> cells, Func<CellSpots, List<FreeSpot>> spotsOf)
        {
            var pairs = new List<(CellSpots, FreeSpot)>();
            foreach (CellSpots cell in cells)
            {
                foreach (FreeSpot spot in spotsOf(cell))
                {
                    pairs.Add((cell, spot));
                }
            }

            return pairs;
        }

        private void PlaceHazards()
        {
            _plan.Hazards.AddRange(_belt.Example.Hazards.FindAll(hazard => hazard.Scope != null && IsScopeOpen(hazard.Scope)));
            int fixedCount = _plan.Hazards.Count;
            List<SolidShape> keepClear = HazardFreeZones();
            foreach (DepthRules rules in _spawns.Depths)
            {
                List<PlacedChunk> chunks = _layout.Chunks.FindAll(chunk => chunk.Cell.Depth == rules.Depth);
                var options = new List<(PlacedChunk Chunk, List<List<HazardData>> Markers)>();
                foreach (PlacedChunk chunk in chunks)
                {
                    List<List<HazardData>> markers = HazardOptions(chunk, keepClear);
                    if (markers.Count > 0)
                    {
                        options.Add((chunk, markers));
                    }
                }

                int wanted = (int)Math.Floor(rules.HazardChunkRatio * chunks.Count + 0.5);
                List<(PlacedChunk Chunk, List<List<HazardData>> Markers)> order = _random.Shuffled(options);
                // Reward chunks are guarded first.
                List<(PlacedChunk Chunk, List<List<HazardData>> Markers)> guarded =
                    order.FindAll(option => option.Chunk.Chunk.Type == _spawns.HazardFirstChunkType);
                guarded.AddRange(order.FindAll(option => option.Chunk.Chunk.Type != _spawns.HazardFirstChunkType));
                for (int i = 0; i < Math.Min(wanted, guarded.Count); i++)
                {
                    foreach (List<HazardData> marker in guarded[i].Markers)
                    {
                        _plan.Hazards.Add(_random.Pick(marker));
                    }
                }
            }

            KeepWaysPastHazards(fixedCount);
        }

        private List<SolidShape> HazardFreeZones()
        {
            var zones = new List<SolidShape> { _layout.Clear.Airlock, _layout.Clear.Cinder };
            foreach (PlacedPoint beacon in _plan.Beacons)
            {
                zones.Add(BeltGeometry.Circle(beacon.Position, _spawns.HazardBeaconDistance));
            }

            foreach (PocketData pocket in _belt.Pockets)
            {
                foreach (PocketOpening mouth in pocket.Mouths)
                {
                    zones.Add(BeltGeometry.Circle(mouth.Center, mouth.Radius + MouthMargin));
                }
            }

            return zones;
        }

        private List<List<HazardData>> HazardOptions(PlacedChunk chunk, List<SolidShape> keepClear)
        {
            var markers = new List<List<HazardData>>();
            foreach (ChunkMarker marker in chunk.Chunk.Markers)
            {
                var usable = new List<HazardData>();
                foreach (HazardData option in marker.Hazards)
                {
                    var hazard = new HazardData
                    {
                        Id = $"{chunk.Cell.Name}:{option.Id}",
                        ProfileId = option.ProfileId,
                        Start = chunk.ToMap(option.Start),
                        End = chunk.ToMap(option.End)
                    };
                    if (CanPlace(hazard, keepClear))
                    {
                        usable.Add(hazard);
                    }
                }

                if (usable.Count > 0)
                {
                    markers.Add(usable);
                }
            }

            return markers;
        }

        private bool CanPlace(HazardData hazard, List<SolidShape> keepClear)
        {
            SolidShape strip = BeltGeometry.Strip(hazard, _spawns);
            if (!IsInPlay(hazard.Start) || !IsInPlay(hazard.End) || keepClear.Exists(zone => strip.GapTo(zone) <= 0))
            {
                return false;
            }

            // Drifting debris does not pass through wrecks; cables and vents hang on them.
            return !_spawns.HazardShapes[hazard.ProfileId].IsDrifting || !_layout.Obstacles.Overlaps(strip);
        }

        private bool IsInPlay(MapPoint point)
        {
            return _belt.Outline.Contains(point.X, point.Z) && !_belt.IsInHole(point.X, point.Z);
        }

        /// <summary>
        /// Drops rolled hazards, last first, until every pocket and beacon can be reached without crossing one. Places
        /// a landmark's own hazards already guard on purpose do not count.
        /// </summary>
        private void KeepWaysPastHazards(int fixedCount)
        {
            List<SolidShape> strips = _plan.Hazards.ConvertAll(hazard => BeltGeometry.Strip(hazard, _spawns));
            ReachMap withFixed = _layout.Reach.With(strips.GetRange(0, fixedCount));
            var goals = new List<(MapPoint Point, double Within)>();
            goals.AddRange(_layout.PocketCenters.ConvertAll(center => (center, PocketReach)));
            goals.AddRange(_plan.Beacons.ConvertAll(beacon => (beacon.Position, BeaconReach)));
            goals.RemoveAll(goal => !withFixed.CanReach(goal.Point, goal.Within));
            while (strips.Count > fixedCount)
            {
                ReachMap reach = _layout.Reach.With(strips);
                if (goals.TrueForAll(goal => reach.CanReach(goal.Point, goal.Within)))
                {
                    return;
                }

                strips.RemoveAt(strips.Count - 1);
                _plan.Hazards.RemoveAt(_plan.Hazards.Count - 1);
            }
        }

        /// <summary>Open pockets keep their own cache; the rest of a depth's share goes to its cells, one per cell.</summary>
        private bool PlaceCaches()
        {
            var countByDepth = new Dictionary<string, int>();
            foreach (PlacedPoint cache in _belt.Example.Caches)
            {
                if (cache.Scope != null && _layout.OpenPockets.Contains(cache.Scope))
                {
                    _plan.Caches.Add(cache);
                    string depth = _belt.Pockets.Find(pocket => pocket.Id == cache.Scope).Depth;
                    countByDepth.TryGetValue(depth, out int count);
                    countByDepth[depth] = count + 1;
                }
            }

            var used = new HashSet<CellSpots>();
            foreach (DepthRules rules in _spawns.Depths)
            {
                countByDepth.TryGetValue(rules.Depth, out int count);
                for (; count < rules.CacheCount; count++)
                {
                    List<CellSpots> cells = _cells.FindAll(
                        cell => DepthOf(cell) == rules.Depth && cell.Resources.Count > 0 && !used.Contains(cell));
                    if (cells.Count == 0)
                    {
                        return false;
                    }

                    CellSpots cell = _random.Pick(cells);
                    used.Add(cell);
                    _plan.Caches.Add(new PlacedPoint($"CACHE-{cell.Cell.Name}", null, _random.Take(cell.Resources).Position));
                }
            }

            return true;
        }

        private List<(PlacedPoint, string)> RollNodes()
        {
            var nodes = new List<(PlacedPoint, string)>();
            foreach (CellSpots cell in _cells)
            {
                List<SpawnRuleData> entries = _spawns.Entries.FindAll(entry => !entry.IsCreature && entry.ChunkTypes.Contains(cell.ChunkType));
                List<SpawnRuleData> withoutScrap = entries.FindAll(entry => !_spawns.LooseNodes.Contains(entry.ContentId));
                int spotCount = cell.Resources.Count;
                List<FreeSpot> free = cell.Resources.FindAll(spot => _plan.IsAwayFromStops(spot.Position, _spawns.CacheResourceDistance));
                int count = _random.RoundByChance(spotCount * _spawns.ResourceFillRatio * _spawns.Of(DepthOf(cell)).Density);
                int scrapLeft = Math.Max(1, (int)Math.Floor(spotCount * _spawns.ScrapMaxRatio));
                MapPoint? first = null;
                for (int i = 0; i < count && free.Count > 0 && entries.Count > 0; i++)
                {
                    FreeSpot spot = PickClustered(free, first, i);
                    free.Remove(spot);
                    first ??= spot.Position;
                    List<SpawnRuleData> allowed = scrapLeft > 0 || withoutScrap.Count == 0 ? entries : withoutScrap;
                    string contentId = _random.PickWeighted(allowed, entry => entry.Weight).ContentId;
                    if (_spawns.LooseNodes.Contains(contentId))
                    {
                        scrapLeft--;
                    }

                    nodes.Add((new PlacedPoint(spot.Id, contentId, spot.Position), DepthOf(cell)));
                }
            }

            return nodes;
        }

        // The first few nodes of a cell sit together, so a find is worth the detour.
        private FreeSpot PickClustered(List<FreeSpot> free, MapPoint? first, int placed)
        {
            if (first.HasValue && placed < _spawns.MaxClusterSize)
            {
                List<FreeSpot> near = free.FindAll(spot => spot.Position.DistanceTo(first.Value) <= _spawns.ClusterRadius);
                if (near.Count > 0)
                {
                    return _random.Pick(near);
                }
            }

            return _random.Pick(free);
        }

        /// <summary>What an open pocket holds replaces rolled nodes of its depth, so a trip's total stays the same.</summary>
        private void MakeRoomForPocketRewards(List<(PlacedPoint Node, string Depth)> rolled, Mulberry32 random)
        {
            foreach (PocketData pocket in _belt.Pockets)
            {
                if (!_layout.OpenPockets.Contains(pocket.Id))
                {
                    continue;
                }

                int rewards = _belt.Example.Nodes.FindAll(node => node.Scope == pocket.Id).Count;
                for (int i = 0; i < rewards; i++)
                {
                    List<(PlacedPoint Node, string Depth)> sameDepth = rolled.FindAll(entry => entry.Depth == pocket.Depth);
                    if (sameDepth.Count > 0)
                    {
                        rolled.Remove(random.Pick(sameDepth));
                    }
                }
            }
        }

        private static uint SeedFrom(List<(PlacedPoint Node, string Depth)> nodes, uint start)
        {
            uint hash = start;
            foreach ((PlacedPoint node, _) in nodes)
            {
                hash = unchecked(hash * 31
                    + (uint)(int)Math.Floor(node.Position.X * 100 + 0.5) + (uint)(int)Math.Floor(node.Position.Z * 100 + 0.5));
            }

            return hash;
        }

        /// <summary>
        /// Turns spare nodes near the station into the ore a repair needs, or moves one to an empty cell that can hold
        /// it. False when neither works.
        /// </summary>
        private bool TopUpRequiredNodes(List<(PlacedPoint Node, string Depth)> rolled)
        {
            bool IsNear(PlacedPoint node) => _spawns.RequiredNodeDepths.Contains(_belt.DepthAt(node.Position.X, node.Position.Z));
            int CountOf(string contentId) =>
                _plan.Nodes.FindAll(node => node.ContentId == contentId && IsNear(node)).Count
                + rolled.FindAll(entry => entry.Node.ContentId == contentId && IsNear(entry.Node)).Count;
            int MinimumOf(string contentId) => _spawns.RequiredNodes.Find(required => required.ContentId == contentId).Count;
            bool IsIn(PlacedPoint node, CellSpots cell) => node.Id.StartsWith(cell.Cell.Name + ":", StringComparison.Ordinal);

            foreach ((string contentId, int minimum) in _spawns.RequiredNodes)
            {
                List<CellSpots> fitting = _cells.FindAll(cell => _spawns.Entries.Exists(
                    entry => entry.ContentId == contentId && entry.ChunkTypes.Contains(cell.ChunkType)));
                while (CountOf(contentId) < minimum)
                {
                    bool IsSpare(PlacedPoint node) =>
                        IsNear(node) && node.ContentId != contentId && CountOf(node.ContentId) > MinimumOf(node.ContentId);
                    int swap = rolled.FindIndex(entry => IsSpare(entry.Node) && fitting.Exists(cell => IsIn(entry.Node, cell)));
                    if (swap >= 0)
                    {
                        PlacedPoint node = rolled[swap].Node;
                        rolled[swap] = (new PlacedPoint(node.Id, contentId, node.Position), rolled[swap].Depth);
                        continue;
                    }

                    FreeSpot free = fitting
                        .FindAll(cell => !rolled.Exists(entry => IsIn(entry.Node, cell)))
                        .SelectMany(cell => cell.Resources)
                        .FirstOrDefault(spot => _spawns.RequiredNodeDepths.Contains(_belt.DepthAt(spot.Position.X, spot.Position.Z))
                            && _plan.IsAwayFromStops(spot.Position, _spawns.CacheResourceDistance));
                    int moved = rolled.FindIndex(entry => IsSpare(entry.Node));
                    if (free == null || moved < 0)
                    {
                        return false;
                    }

                    rolled[moved] = (new PlacedPoint(free.Id, contentId, free.Position), rolled[moved].Depth);
                }
            }

            return true;
        }

        private void AddExtraOre(Mulberry32 random)
        {
            foreach (DepthRules rules in _spawns.Depths)
            {
                if (rules.Depth == "Far")
                {
                    continue;
                }

                bool IsHere(MapPoint point) => _belt.DepthAt(point.X, point.Z) == rules.Depth;
                double extra = _plan.Nodes.FindAll(node => node.ContentId == OreNode && IsHere(node.Position)).Count * rules.OreBonus;
                List<FreeSpot> free = _cells.SelectMany(cell => cell.Resources)
                    .Where(spot => IsHere(spot.Position) && spot.Position.DistanceTo(_belt.PlayerStart) >= OreStationDistance
                        && _plan.IsAwayFromStops(spot.Position, _spawns.CacheResourceDistance))
                    .ToList();
                for (int count = random.RoundByChance(extra); count > 0; count--)
                {
                    free.RemoveAll(spot => !_plan.Nodes.TrueForAll(node => node.Position.DistanceTo(spot.Position) >= OreSpacing));
                    if (free.Count == 0)
                    {
                        break;
                    }

                    FreeSpot chosen = random.Pick(free);
                    _plan.Nodes.Add(new PlacedPoint(chosen.Id, OreNode, chosen.Position));
                }
            }
        }

        private void PlaceSights(Mulberry32 random)
        {
            foreach (CellSpots cell in _cells)
            {
                // Far is dark: nothing to look at down there.
                if (DepthOf(cell) == "Far")
                {
                    continue;
                }

                SightData look = random.Pick(_belt.Sights);
                var positions = new List<MapPoint>();
                if (cell.Chunk?.Chunk.SightPosition is MapPoint own)
                {
                    positions.Add(cell.Chunk.ToMap(own));
                }

                var spots = new List<FreeSpot>(cell.Resources);
                spots.AddRange(cell.Creatures);
                positions.AddRange(random.Shuffled(spots).ConvertAll(spot => spot.Position));
                int index = positions.FindIndex(IsVisible);
                if (index >= 0)
                {
                    _plan.Sights.Add(new PlacedSight($"{cell.Cell.Name}:MN", look, positions[index]));
                }
            }
        }

        private bool IsVisible(MapPoint point)
        {
            return _belt.Outline.Contains(point.X, point.Z)
                && _belt.Outline.Nearest(point.X, point.Z, out _, out _) > SightShoreDistance
                && Array.TrueForAll(
                    s_sightSteps, step => _layout.Obstacles.IsClear(new MapPoint(point.X - step, point.Z - step), SightRadius));
        }
    }
}
