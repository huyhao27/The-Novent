using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>
    /// What the crew uncovers by flying: the fog around each of them, and the ore and boxes come near.
    /// Runs on every machine from the same synced positions, so nothing is sent while flying.
    /// </summary>
    public sealed class MapScout : ISimulationSystem
    {
        private const string LooseKind = "Loose";

        private readonly ITripMap _map;
        private readonly IStation _station;
        private readonly Func<IFlyers> _flyers;
        private readonly IMapFog _fog;
        private readonly float _radius;
        private readonly IReadOnlyList<MapRegion> _regions;

        public MapScout(ITripMap map, IStation station, Func<IFlyers> flyers, IMapFog fog, float radius,
            IReadOnlyList<MapRegion> regions)
        {
            _map = map;
            _station = station;
            _flyers = flyers;
            _fog = fog;
            _radius = radius;
            _regions = regions;
        }

        public int Order => SimulationOrder.Map;

        public bool IsRunning => _map.Current != null;

        public void Step(float deltaTime)
        {
            var flyers = _flyers();
            if (flyers == null)
            {
                return;
            }
            var scene = _map.Current;
            var grid = _fog.Of(scene);
            // As web 164: ore and boxes are marked only once the mooring works.
            var isMarking = _station.IsWorking(GameIds.RoomMooring);
            var all = flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                var from = all[i].Position;
                grid.Open(from, _radius);
                for (var r = 0; scene.Id == SceneIds.Belt && r < _regions.Count; r++)
                {
                    if (!_fog.Areas.Contains(_regions[r].Id) && _regions[r].Contains(from))
                    {
                        _fog.Areas.Add(_regions[r].Id);
                    }
                }
                if (isMarking)
                {
                    DiscoverPockets(scene, from);
                }
                for (var n = 0; isMarking && n < scene.Nodes.Count; n++)
                {
                    var node = scene.Nodes[n];
                    if (!node.IsDone && node.Definition.Kind != LooseKind
                        && (node.Position - from).sqrMagnitude <= _radius * _radius)
                    {
                        _map.Seen.Add(node.Id);
                    }
                }
            }
        }

        private void DiscoverPockets(MapScene scene, Vector2 from)
        {
            foreach (var mark in scene.Marks)
            {
                var mouths = mark.PocketMouths;
                if (mouths == null || _map.Seen.Contains(mark.Id))
                {
                    continue;
                }
                for (var i = 0; i < mouths.Count; i++)
                {
                    // Earlier saves stored an individual key for each secondary mouth.
                    if ((mouths[i] - from).sqrMagnitude <= mark.DiscoveryRadius * mark.DiscoveryRadius
                        || (i > 0 && _map.Seen.Contains($"{mark.Id}:{i + 1}")))
                    {
                        _map.Seen.Add(mark.Id);
                        break;
                    }
                }
            }
        }
    }
}
