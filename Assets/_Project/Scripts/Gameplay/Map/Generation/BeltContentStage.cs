using System;
using System.Collections.Generic;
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
        private const double GroupDistance = 3;
        private const string GlowCavern = "NG-8";
        private const string GlowCavernSpecies = "DL-G05";

        // Hand-made cells carry free spots without markers: two of their habitats, one spot in six for creatures.
        private const string HandMadeCellType = "OpenArea";
        private const int CreatureSpotStep = 6;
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
            PlaceCreatures();
            MakeRoomForPocketRewards(rolled);
            _plan.Nodes.AddRange(_belt.Example.Nodes.FindAll(node => node.Scope != null && IsScopeOpen(node.Scope)));
            foreach ((PlacedPoint node, _) in rolled)
            {
                _plan.Nodes.Add(node);
            }

            PlaceSights();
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

        private bool IsAwayFromStops(MapPoint point, double distance)
        {
            return _plan.Caches.TrueForAll(cache => cache.Position.DistanceTo(point) >= distance)
                && _plan.Beacons.TrueForAll(beacon => beacon.Position.DistanceTo(point) >= distance);
        }

        private List<(PlacedPoint, string)> RollNodes()
        {
            var nodes = new List<(PlacedPoint, string)>();
            foreach (CellSpots cell in _cells)
            {
                List<SpawnRuleData> entries = _spawns.Entries.FindAll(entry => !entry.IsCreature && entry.ChunkTypes.Contains(cell.ChunkType));
                List<SpawnRuleData> withoutScrap = entries.FindAll(entry => !_spawns.LooseNodes.Contains(entry.ContentId));
                int spotCount = cell.Resources.Count;
                List<FreeSpot> free = cell.Resources.FindAll(spot => IsAwayFromStops(spot.Position, _spawns.CacheResourceDistance));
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

        private void PlaceCreatures()
        {
            foreach (DepthRules rules in _spawns.Depths)
            {
                var free = new List<(CellSpots Cell, FreeSpot Spot)>();
                foreach (CellSpots cell in _cells)
                {
                    if (DepthOf(cell) == rules.Depth)
                    {
                        free.AddRange(cell.Creatures.FindAll(spot => IsAwayFromStops(spot.Position, GroupDistance)).ConvertAll(spot => (cell, spot)));
                    }
                }

                List<SpawnRuleData> species = _spawns.Entries.FindAll(
                    entry => entry.IsCreature && entry.DepthTags.Contains(rules.Depth) && entry.IsAllowedIn(_phaseId));
                int count = _random.RoundByChance(free.Count * _spawns.CreatureFillRatio * rules.Density);
                PocketData cavern = _belt.Pockets.Find(pocket => pocket.Id == GlowCavern);
                if (cavern != null && cavern.Depth == rules.Depth && _layout.OpenPockets.Contains(GlowCavern))
                {
                    // The cavern's nest comes out of the depth's share.
                    _plan.Creatures.Add(Group($"{GlowCavern}:C1", GlowCavernSpecies, cavern.Rooms[0].Center));
                    count--;
                }

                PlaceGroups(rules, free, species, count);
            }
        }

        private void PlaceGroups(DepthRules rules, List<(CellSpots Cell, FreeSpot Spot)> free, List<SpawnRuleData> species, int count)
        {
            var groups = new Dictionary<(CellSpots, string), int>();
            while (count > 0 && species.Count > 0)
            {
                SpawnRuleData entry = _random.PickWeighted(species, candidate => candidate.Weight);
                bool isLimited = rules.MaxGroupsPerCell.TryGetValue(entry.ContentId, out int limit);
                List<(CellSpots Cell, FreeSpot Spot)> fitting = free.FindAll(option =>
                {
                    groups.TryGetValue((option.Cell, entry.ContentId), out int inCell);
                    return (!isLimited || inCell < limit) && entry.HabitatTags.TrueForAll(option.Spot.HabitatTags.Contains);
                });
                if (fitting.Count == 0)
                {
                    species.Remove(entry);
                    continue;
                }

                (CellSpots Cell, FreeSpot Spot) chosen = _random.Pick(fitting);
                free.Remove(chosen);
                groups.TryGetValue((chosen.Cell, entry.ContentId), out int placed);
                groups[(chosen.Cell, entry.ContentId)] = placed + 1;
                _plan.Creatures.Add(Group(chosen.Spot.Id, entry.ContentId, chosen.Spot.Position));
                count--;
            }
        }

        private PlacedPoint Group(string id, string speciesId, MapPoint position)
        {
            (int min, int max) = _spawns.GroupSizes[speciesId];
            return new PlacedPoint(id, speciesId, position, null, _random.Between(min, max));
        }

        /// <summary>What an open pocket holds replaces rolled nodes of its depth, so a trip's total stays the same.</summary>
        private void MakeRoomForPocketRewards(List<(PlacedPoint Node, string Depth)> rolled)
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
                        rolled.Remove(_random.Pick(sameDepth));
                    }
                }
            }
        }

        private void PlaceSights()
        {
            foreach (CellSpots cell in _cells)
            {
                // Far is dark: nothing to look at down there.
                if (DepthOf(cell) == "Far")
                {
                    continue;
                }

                SightData look = _random.Pick(_belt.Sights);
                var positions = new List<MapPoint>();
                if (cell.Chunk?.Chunk.SightPosition is MapPoint own)
                {
                    positions.Add(cell.Chunk.ToMap(own));
                }

                var spots = new List<FreeSpot>(cell.Resources);
                spots.AddRange(cell.Creatures);
                positions.AddRange(_random.Shuffled(spots).ConvertAll(spot => spot.Position));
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
