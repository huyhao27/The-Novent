using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Door, roof and name state for one player's view of the station.</summary>
    public sealed class StationDoors
    {
        private const string Movement = "StationMovement";
        private const string Row = "c1";

        private readonly Dictionary<string, Door> _doors = new();
        private readonly Door _hub = new();
        private readonly float _openDistance;
        private readonly float _closeDistance;
        private readonly float _nameDistance;
        private readonly float _nameHideDistance;
        private readonly float _fadeSeconds;
        private readonly bool _isFadeByDistance;
        private string _lastCrossed;
        private bool _hasPosition;

        public StationDoors(StationPlan plan, IContentDatabase content)
        {
            _openDistance = content.Number(Movement, Row, "DoorOpenDistance");
            _closeDistance = content.Number(Movement, Row, "DoorCloseDistance");
            _nameDistance = content.Number(Movement, Row, "DoorNameDistance");
            _nameHideDistance = content.Number(Movement, Row, "DoorNameHideDistance");
            _fadeSeconds = content.Number(Movement, Row, "DoorFadeSeconds");
            _isFadeByDistance = content.Number(Movement, Row, "DoorFadeByDistance") == 1f;
            foreach (var spot in plan.Spots)
            {
                var space = plan.Space(spot.RoomId);
                var position = space.Plan.Center;
                var best = float.PositiveInfinity;
                var hub = plan.Space(StationLayoutSettings.Hub).Plan.Center;
                foreach (var opening in space.Openings)
                {
                    var center = (opening.From + opening.To) * 0.5f;
                    var distance = (center - hub).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        position = center;
                    }
                }

                _doors.Add(space.Id, new Door { Position = position });
            }
        }

        public string CurrentRoom { get; private set; }

        public string NamedRoom { get; private set; }

        public float ShareOf(string spaceId)
        {
            return spaceId == StationLayoutSettings.Hub ? _hub.Share : _doors[spaceId].Share;
        }

        public Vector2 PositionOf(string roomId)
        {
            return _doors[roomId].Position;
        }

        public void Reset()
        {
            _hasPosition = false;
            CurrentRoom = NamedRoom = _lastCrossed = null;
        }

        /// <param name="roomId">Null while outside the side rooms.</param>
        public void Step(string roomId, Vector2 position, float deltaTime, bool isMotionReduced)
        {
            string nearest = null;
            var nearestDistance = float.PositiveInfinity;
            foreach (var pair in _doors)
            {
                var door = pair.Value;
                door.Distance = Vector2.Distance(position, door.Position);
                if (door.Distance < nearestDistance)
                {
                    nearest = pair.Key;
                    nearestDistance = door.Distance;
                }
            }

            if (_hasPosition && roomId != CurrentRoom)
            {
                _lastCrossed = roomId ?? CurrentRoom;
            }
            else if (_lastCrossed != null && _doors[_lastCrossed].Distance > _nameHideDistance)
            {
                _lastCrossed = null;
            }

            NamedRoom = nearest != _lastCrossed && (nearestDistance <= _nameDistance ||
                (nearest == NamedRoom && nearestDistance <= _nameHideDistance)) ? nearest : null;
            CurrentRoom = roomId;

            UpdateRoof(_hub, roomId == null, nearestDistance, deltaTime, isMotionReduced);
            foreach (var pair in _doors)
            {
                UpdateRoof(pair.Value, pair.Key == roomId, pair.Value.Distance, deltaTime, isMotionReduced);
            }
            _hasPosition = true;
        }

        private void UpdateRoof(Door door, bool isInside, float distance, float deltaTime, bool isMotionReduced)
        {
            var isOpen = isInside || distance <= _openDistance ||
                (_hasPosition && door.IsOpen && distance <= _closeDistance);
            var target = isOpen ? 1f : 0f;
            if (_isFadeByDistance && !isMotionReduced && !isInside)
            {
                door.Share = Mathf.InverseLerp(_closeDistance, _openDistance, distance);
            }
            else
            {
                door.Share = !_hasPosition || isMotionReduced || _fadeSeconds <= 0f
                    ? target
                    : Mathf.MoveTowards(door.Share, target, deltaTime / _fadeSeconds);
            }

            door.IsOpen = isOpen && door.Share > 0f;
        }

        private sealed class Door
        {
            public Vector2 Position;
            public float Distance;
            public float Share;
            public bool IsOpen;
        }
    }
}
