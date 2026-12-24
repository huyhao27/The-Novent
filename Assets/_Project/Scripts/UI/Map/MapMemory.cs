using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>
    /// Places and Oxy caches the crew came near on this trip. The map is rolled again for the next trip,
    /// so what was seen is forgotten with it.
    /// </summary>
    public sealed class MapMemory : IDisposable
    {
        /// <summary>u; about what a flyer sees around them.</summary>
        private const float CacheSightRadius = 12f;

        private readonly HashSet<string> _seen = new();

        public MapMemory()
        {
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
        }

        public bool Knows(MapMark mark)
        {
            return mark.DiscoveryRadius <= 0f || _seen.Contains(mark.Id);
        }

        public bool Knows(OxygenCachePoint cache)
        {
            return _seen.Contains(cache.Id);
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
                if (mark.DiscoveryRadius > 0f && IsWithin(from, mark.Position, mark.DiscoveryRadius))
                {
                    _seen.Add(mark.Id);
                }
            }
            for (var i = 0; i < scene.Caches.Count; i++)
            {
                if (IsWithin(from, scene.Caches[i].Position, CacheSightRadius))
                {
                    _seen.Add(scene.Caches[i].Id);
                }
            }
        }

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _seen.Clear();
        }

        private static bool IsWithin(Vector2 from, Vector2 to, float radius)
        {
            return (to - from).sqrMagnitude <= radius * radius;
        }
    }
}
