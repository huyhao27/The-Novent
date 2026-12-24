using System.Collections.Generic;
using Novent.Core.Pooling;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Plays effect prefabs from the pool and takes them back when their time is up.</summary>
    public sealed class EffectSpawner
    {
        private readonly PoolService _pool;
        private readonly List<(GameObject Instance, float Left)> _playing = new();

        public EffectSpawner(PoolService pool)
        {
            _pool = pool;
        }

        /// <summary>Returns false when the slot is empty, so the caller draws its own.</summary>
        public bool TryPlay(GameObject prefab, Vector3 position, Vector2 direction, float seconds)
        {
            if (prefab == null)
            {
                return false;
            }
            var rotation = direction == Vector2.zero
                ? Quaternion.identity
                : Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y));
            _playing.Add((_pool.Spawn(prefab, position, rotation), seconds));
            return true;
        }

        public void Step(float deltaTime)
        {
            for (var i = _playing.Count - 1; i >= 0; i--)
            {
                var (instance, left) = _playing[i];
                if (left > deltaTime)
                {
                    _playing[i] = (instance, left - deltaTime);
                    continue;
                }
                _pool.Despawn(instance);
                _playing.RemoveAt(i);
            }
        }

        public void Clear()
        {
            foreach (var (instance, _) in _playing)
            {
                _pool.Despawn(instance);
            }
            _playing.Clear();
        }
    }
}
