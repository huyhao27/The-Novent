using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// The hand-checked map with every pocket open, for a seed that does not work out. It has no creature markers, so
    /// Driftlife is scattered over free space from the same seed.
    /// </summary>
    internal sealed class ExamplePlan
    {
        private const string GlowCavern = "NG-8";
        private const string GlowCavernSpecies = "DL-G05";
        private const int MaxTries = 4000;
        private const double ShoreDistance = 4;
        private const double GroupDistance = 10;
        private const double GroupRadius = 2;

        // Average groups per depth of the generated maps.
        private static readonly (string Depth, int Groups)[] s_groups = { ("Near", 4), ("Mid", 8), ("Far", 27) };

        private readonly BeltData _belt;
        private readonly BeltPlan _plan = new();
        private readonly List<SolidData> _solids;
        private readonly Mulberry32 _random;

        private ExamplePlan(BeltData belt, uint seed)
        {
            _belt = belt;
            _random = new Mulberry32(Mulberry32.Hash(seed, "dang-a:driftlife"));
            _solids = new List<SolidData>(belt.Fixtures);
            _solids.AddRange(belt.Example.Solids);
        }

        public static BeltPlan Build(BeltData belt, uint seed, string phaseId)
        {
            return new ExamplePlan(belt, seed).Build(phaseId);
        }

        private BeltPlan Build(string phaseId)
        {
            ExampleMapData example = _belt.Example;
            _plan.Solids.AddRange(example.Solids);
            _plan.Nodes.AddRange(example.Nodes);
            _plan.Hazards.AddRange(example.Hazards);
            _plan.Beacons.AddRange(example.Beacons);
            _plan.Caches.AddRange(example.Caches);
            _plan.OpenPockets.UnionWith(_belt.Pockets.ConvertAll(pocket => pocket.Id));

            // The airlock groups stand in the same places for every seed; only their sizes follow it.
            CreaturePlacer.PlaceStationGroups(
                _belt, _plan, new Mulberry32(Mulberry32.Hash(0, "dang-a:driftlife")), _random, HasStationRoom);

            PocketData cavern = _belt.Pockets.Find(pocket => pocket.Id == GlowCavern);
            if (cavern != null)
            {
                Place(cavern.Rooms[0].Center, GlowCavernSpecies);
            }

            foreach ((string depth, int groups) in s_groups)
            {
                Scatter(depth, groups, _belt.Spawns.Entries.FindAll(
                    entry => entry.IsCreature && entry.DepthTags.Contains(depth) && entry.IsAllowedIn(phaseId)));
            }

            return _plan;
        }

        private void Scatter(string depth, int groups, List<SpawnRuleData> species)
        {
            int placed = 0;
            for (int attempt = 0; placed < groups && species.Count > 0 && attempt < MaxTries; attempt++)
            {
                double x = _random.Range(_belt.Outline.MinX, _belt.Outline.MaxX);
                double z = _random.Range(_belt.Outline.MinZ, _belt.Outline.MaxZ);
                var point = new MapPoint(x, z);
                if (_belt.DepthAt(x, z) == depth && IsRoomy(point))
                {
                    Place(point, _random.PickWeighted(species, entry => entry.Weight).ContentId);
                    placed++;
                }
            }
        }

        private bool HasStationRoom(MapPoint point)
        {
            double clearance = _belt.Spawns.CreaturePlacement.ObstacleClearance;
            return _belt.Outline.Contains(point.X, point.Z)
                && _belt.Outline.Nearest(point.X, point.Z, out _, out _) > clearance
                && !_belt.IsInHole(point.X, point.Z)
                && _solids.TrueForAll(solid => !solid.Shape.TryContact(point.X, point.Z, clearance, out SolidContact _));
        }

        private bool IsRoomy(MapPoint point)
        {
            return _belt.Outline.Contains(point.X, point.Z)
                && _belt.Outline.Nearest(point.X, point.Z, out _, out _) >= ShoreDistance
                && point.DistanceTo(_belt.PlayerStart) >= _belt.Spawns.CreaturePlacement.EmberRadius
                && !_belt.IsInHole(point.X, point.Z)
                && _solids.TrueForAll(solid => !solid.Shape.TryContact(point.X, point.Z, GroupRadius, out SolidContact _))
                && _plan.Creatures.TrueForAll(group => group.Position.DistanceTo(point) >= GroupDistance);
        }

        private void Place(MapPoint point, string speciesId)
        {
            (int min, int max) = _belt.Spawns.GroupSizes[speciesId];
            _plan.Creatures.Add(new PlacedPoint(
                $"DL-{_plan.Creatures.Count + 1}", speciesId, point, null, _random.Between(min, max)));
        }
    }
}
