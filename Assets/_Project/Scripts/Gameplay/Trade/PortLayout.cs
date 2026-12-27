using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>The port room: positions, its collision and which spot is in reach.</summary>
    public sealed class PortLayout : IPortLayout
    {
        private readonly TradeSettings _settings;
        private readonly List<PortSpot> _spots = new();

        public PortLayout(TradeSettings settings, float interactRange)
        {
            _settings = settings;
            InteractRange = interactRange;
            Floor = new Rect(-settings.FloorSize * 0.5f, settings.FloorSize);

            for (var i = 0; i < settings.Counter.Length; i++)
            {
                _spots.Add(new PortSpot(PortSpotKind.Counter, i, settings.Counter[i]));
            }
            _spots.Add(new PortSpot(PortSpotKind.Stash, 0, settings.Stash));
            _spots.Add(new PortSpot(PortSpotKind.Cooling, 0, settings.Cooling));
            _spots.Add(new PortSpot(PortSpotKind.Waste, 0, settings.Waste));
            for (var i = 0; i < settings.Docks.Length; i++)
            {
                _spots.Add(new PortSpot(PortSpotKind.Dock, i, settings.Docks[i]));
            }

            var solids = new List<MapSolid>(settings.Blocks.Length);
            foreach (var block in settings.Blocks)
            {
                solids.Add(MapSolid.Box(block.Id, "Port", block.Center, block.HalfSize * 2f, 0f, settings.BlockHeight));
            }
            Geometry = new MapGeometry(solids, Floor);
        }

        public IMapGeometry Geometry { get; }

        public Rect Floor { get; }

        public Vector2 Fabricator => _settings.Fabricator;

        public int CounterSlots => _settings.Counter.Length;

        public Vector2 Counter(int slot) => _settings.Counter[slot];

        public Vector2 Stash => _settings.Stash;

        public Vector2 Cooling => _settings.Cooling;

        public Vector2 Waste => _settings.Waste;

        public int DockCount => _settings.Docks.Length;

        public Vector2 Dock(int index) => _settings.Docks[index];

        public float InteractRange { get; }

        /// <summary>A point beyond the edge of the floor a dock opens through.</summary>
        /// <param name="along">u along the edge from the dock spot.</param>
        /// <param name="beyond">u outside the floor.</param>
        public Vector2 AtDockEdge(int dock, float along, float beyond)
        {
            var spot = Dock(dock);
            var north = Floor.yMax - spot.y;
            var east = Floor.xMax - spot.x;
            var south = spot.y - Floor.yMin;
            var west = spot.x - Floor.xMin;
            var nearest = Mathf.Min(Mathf.Min(north, east), Mathf.Min(south, west));
            return nearest == north ? new Vector2(spot.x + along, Floor.yMax + beyond)
                : nearest == east ? new Vector2(Floor.xMax + beyond, spot.y + along)
                : nearest == south ? new Vector2(spot.x + along, Floor.yMin - beyond)
                : new Vector2(Floor.xMin - beyond, spot.y + along);
        }

        /// <summary>The closest spot within reach; Kind is None when there is none.</summary>
        public PortSpot Nearest(Vector2 position)
        {
            var best = default(PortSpot);
            var bestDistance = InteractRange;
            foreach (var spot in _spots)
            {
                var distance = Vector2.Distance(spot.Position, position);
                if (distance <= bestDistance)
                {
                    best = spot;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public bool IsInReach(Vector2 position, PortSpotKind kind, int index)
        {
            foreach (var spot in _spots)
            {
                if (spot.Kind == kind && spot.Index == index)
                {
                    return Vector2.Distance(spot.Position, position) <= InteractRange;
                }
            }
            return false;
        }
    }
}
