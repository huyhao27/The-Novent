using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>Holds the fog grid of every scene of the open world.</summary>
    public sealed class MapFog : IMapFog
    {
        // u; the open rim lets a flyer some way past the map's own bounds.
        private const int RimMargin = 32;

        private readonly Dictionary<string, FogGrid> _grids = new();
        // Saved scenes nobody has asked for since the world opened.
        private readonly List<SavedFog> _waiting = new();
        private readonly HashSet<string> _areas = new();

        public ISet<string> Areas => _areas;

        public FogGrid Of(MapScene scene)
        {
            if (_grids.TryGetValue(scene.Id, out var grid))
            {
                return grid;
            }
            var bounds = scene.Geometry.Bounds;
            var margin = scene.Outline.Count > 0 ? RimMargin : 1;
            var minX = Mathf.FloorToInt(bounds.xMin) - margin;
            var minZ = Mathf.FloorToInt(bounds.yMin) - margin;
            grid = new FogGrid(
                minX, minZ, Mathf.CeilToInt(bounds.xMax) + margin - minX, Mathf.CeilToInt(bounds.yMax) + margin - minZ);
            for (var i = _waiting.Count - 1; i >= 0; i--)
            {
                if (_waiting[i].SceneId == scene.Id)
                {
                    grid.Merge(_waiting[i]);
                    _waiting.RemoveAt(i);
                }
            }
            _grids.Add(scene.Id, grid);
            return grid;
        }

        public MapFogSaveData Capture()
        {
            var data = new MapFogSaveData
            {
                Scenes = new List<SavedFog>(_waiting), Areas = new List<string>(_areas)
            };
            foreach (var pair in _grids)
            {
                data.Scenes.Add(pair.Value.Capture(pair.Key));
            }
            return data;
        }

        public void Restore(MapFogSaveData data)
        {
            _grids.Clear();
            _waiting.Clear();
            _areas.Clear();
            if (data?.Areas != null)
            {
                _areas.UnionWith(data.Areas);
            }
            if (data?.Scenes != null)
            {
                _waiting.AddRange(data.Scenes);
            }
        }
    }
}
