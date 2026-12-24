using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// What the player has seen of a space. The bot only knows what came within view, so it has to look
    /// for loot like a player and cannot read the map data.
    /// </summary>
    internal sealed class Scout
    {
        // Half the height of the trip camera's picture.
        private const float View = 10f;
        private const float Cell = 8f;

        private readonly MapScene _scene;
        private readonly HashSet<string> _seen = new();
        private readonly List<Vector2> _unseen = new();

        public Scout(MapScene scene, float maxX)
        {
            _scene = scene;
            var outline = scene.Outline.Count > 0 ? new MapOutline(scene.Outline) : null;
            var bounds = scene.Geometry.Bounds;
            for (var x = bounds.xMin + Cell / 2f; x < Mathf.Min(bounds.xMax, maxX); x += Cell)
            {
                for (var z = bounds.yMin + Cell / 2f; z < bounds.yMax; z += Cell)
                {
                    var center = new Vector2(x, z);
                    if (outline == null || outline.Contains(center))
                    {
                        _unseen.Add(center);
                    }
                }
            }
        }

        public List<MapNode> Nodes { get; } = new();

        public List<OxygenCachePoint> Caches { get; } = new();

        public IReadOnlyList<Vector2> Unseen => _unseen;

        public void Look(Vector2 from)
        {
            _unseen.RemoveAll(cell => (cell - from).sqrMagnitude < View * View * 0.8f);
            foreach (var node in _scene.Nodes)
            {
                if (IsInView(from, node.Position) && _seen.Add(node.Id))
                {
                    Nodes.Add(node);
                }
            }
            foreach (var cache in _scene.Caches)
            {
                if (IsInView(from, cache.Position) && _seen.Add(cache.Id))
                {
                    Caches.Add(cache);
                }
            }
        }

        /// <summary>A place that turned out closed: not worth trying again.</summary>
        public void GiveUp(Vector2 cell)
        {
            _unseen.Remove(cell);
        }

        public static bool IsInView(Vector2 from, Vector2 target)
        {
            return (target - from).sqrMagnitude <= View * View;
        }
    }
}
