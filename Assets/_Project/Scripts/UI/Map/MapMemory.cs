using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>Marks the places and Oxy caches the crew comes near. The map keeps the set for the day.</summary>
    public sealed class MapMemory
    {
        /// <summary>u; about what a flyer sees around them.</summary>
        private const float CacheSightRadius = 12f;

        private readonly Func<ISet<string>> _set;

        private const string AreaLabel = "AreaLabel";

        private readonly Func<ISet<string>> _areas;

        /// <param name="areas">Regions entered; null, or a null set, names every region.</param>
        public MapMemory(Func<ISet<string>> seen, Func<ISet<string>> areas = null)
        {
            _set = seen;
            _areas = areas;
        }

        private ISet<string> Seen => _set();

        public bool Knows(MapMark mark)
        {
            if (mark.Kind == AreaLabel && _areas?.Invoke() is { } entered)
            {
                return entered.Contains(mark.Id);
            }
            return mark.DiscoveryRadius <= 0f || Seen.Contains(mark.Id);
        }

        public bool Knows(MapNode node)
        {
            return Seen.Contains(node.Id);
        }

        public bool Knows(OxygenCachePoint cache)
        {
            return Seen.Contains(cache.Id);
        }

        public void Look(MapScene scene, IReadOnlyList<IFlyer> crew)
        {
            for (var i = 0; i < crew.Count; i++)
            {
                Look(scene, crew[i].Position);
            }
        }

        public void Look(MapScene scene, Vector2 from)
        {
            for (var i = 0; i < scene.Marks.Count; i++)
            {
                var mark = scene.Marks[i];
                if (mark.PocketMouths == null && mark.DiscoveryRadius > 0f && IsWithin(from, mark.Position, mark.DiscoveryRadius))
                {
                    Seen.Add(mark.Id);
                }
            }
            for (var i = 0; i < scene.Caches.Count; i++)
            {
                if (IsWithin(from, scene.Caches[i].Position, CacheSightRadius))
                {
                    Seen.Add(scene.Caches[i].Id);
                }
            }
        }

        private static bool IsWithin(Vector2 from, Vector2 to, float radius)
        {
            return (to - from).sqrMagnitude <= radius * radius;
        }
    }
}
