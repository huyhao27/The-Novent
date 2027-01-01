using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// Pushing into a corner, a door frame or a notch: a short way round to the point just ahead, followed
    /// while the push stays the same (web 164, diVong). A long way round, or one that gains nothing, is none.
    /// </summary>
    public sealed class Detour
    {
        private const float Ahead = 1.2f;
        private const float Longest = 3f * Ahead;
        private const float CellSize = 0.25f;
        private const float RetrySeconds = 0.2f;

        private readonly GridPathfinder _paths;
        private readonly List<Vector2> _path = new();
        private Vector2 _push;
        private float _wait;

        public Detour(IMapGeometry room, float bodyRadius)
        {
            _paths = new GridPathfinder(room, bodyRadius, CellSize);
        }

        public bool IsUnderWay(Vector2 push) => _path.Count > 0 && Vector2.Dot(_push, push) > 0.9f;

        public void Forget()
        {
            _path.Clear();
            _wait = 0f;
        }

        /// <summary>Where to head from here; false when there is no short way round.</summary>
        /// <param name="push">Unit direction of the stick.</param>
        /// <param name="reach">How far one step goes, u.</param>
        public bool TryHead(Vector2 position, Vector2 push, float reach, float deltaTime, out Vector2 waypoint)
        {
            _wait -= deltaTime;
            if (!IsUnderWay(push))
            {
                if (_wait > 0f && Vector2.Dot(_push, push) > 0.9f)
                {
                    waypoint = default;
                    return false;
                }
                Find(position, push);
            }
            while (_path.Count > 0 && Vector2.Distance(position, _path[0]) <= reach * 0.5f)
            {
                _path.RemoveAt(0);
            }
            waypoint = _path.Count > 0 ? _path[0] : default;
            return _path.Count > 0;
        }

        private void Find(Vector2 position, Vector2 push)
        {
            _push = push;
            _wait = RetrySeconds;
            _path.Clear();
            if (!_paths.SetTarget(position + push * Ahead, Longest) || !_paths.TryGetPath(position, _path))
            {
                return;
            }
            var length = 0f;
            var last = position;
            foreach (var point in _path)
            {
                length += Vector2.Distance(last, point);
                last = point;
            }
            if (Vector2.Dot(last - position, push) <= Ahead / 3f || length > Longest)
            {
                _path.Clear();
            }
        }
    }
}
