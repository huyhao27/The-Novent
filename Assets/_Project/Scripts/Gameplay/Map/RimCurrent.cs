using System;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>
    /// The current around the belt. Past the shore there is a calm strip to fly in; beyond it the current grips and
    /// carries the flyer back to the gap they left through, then lets go and fades.
    /// </summary>
    internal sealed class RimCurrent
    {
        // Past the grip line and moving less than this share of the push for this long = pinned against a wreck.
        private const double PinnedSpeedRatio = 0.3;
        private const double PinnedSeconds = 0.2;
        // Faster than any flight within a step: a teleport.
        private const float JumpDistance = 2f;
        private const double Tiny = 1e-9;

        private readonly RimData _numbers;
        private readonly MapOutline _shore;
        private readonly double _stepSeconds;

        private Vector2? _last;
        private MapPoint? _exit;
        private double _seconds;
        private double _pinnedSeconds;
        private double _lastDepth;
        private double _startSpeed;
        private double _speed;
        private double _directionX;
        private double _directionZ;

        public RimCurrent(RimData numbers, MapOutline shore, float stepSeconds)
        {
            _numbers = numbers;
            _shore = shore;
            _stepSeconds = stepSeconds;
        }

        public bool IsGripping { get; private set; }

        public void Reset()
        {
            _last = null;
            _exit = null;
            _speed = 0;
            IsGripping = false;
        }

        public Vector2 Step(Vector2 position)
        {
            if (_last.HasValue && (position - _last.Value).sqrMagnitude > JumpDistance * JumpDistance)
            {
                Reset();
            }

            var here = new MapPoint(position.x, position.y);
            // Measured from the grip line: positive inside it.
            double depth = DepthOf(here) + _numbers.CalmWidth;
            if (depth >= 0)
            {
                _exit = here;
            }
            else if (!IsGripping)
            {
                Grip(here);
            }

            if (IsGripping && MayLetGo(position, depth))
            {
                IsGripping = false;
            }

            _last = position;
            if (IsGripping)
            {
                _seconds += _stepSeconds;
                Aim(_exit.Value, here);
                _speed = Math.Max(_startSpeed, _numbers.PushSpeed * Math.Min(1, _seconds / _numbers.RampSeconds));
            }
            else
            {
                _speed = Math.Max(0, _speed - _numbers.ReleaseDeceleration * _stepSeconds);
            }

            return new Vector2((float)(_directionX * _speed), (float)(_directionZ * _speed));
        }

        private void Grip(MapPoint here)
        {
            IsGripping = true;
            _seconds = 0;
            _pinnedSeconds = 0;
            _lastDepth = double.NegativeInfinity;
            // Gripped again while the last push still fades: go on from that speed.
            _startSpeed = _speed;
            _exit ??= OnGripLine(here);
        }

        private bool MayLetGo(Vector2 position, double depth)
        {
            double moved = _last.HasValue ? (position - _last.Value).magnitude : double.PositiveInfinity;
            bool isPinned = depth > 0 && _seconds > _numbers.RampSeconds / 2
                && moved < _speed * _stepSeconds * PinnedSpeedRatio;
            _pinnedSeconds = isPinned ? _pinnedSeconds + _stepSeconds : 0;
            // In a narrow channel the depth shrinks again past its middle: that is as deep as it gets.
            bool isPastMiddle = depth > _numbers.CalmWidth && depth < _lastDepth - 1e-6;
            _lastDepth = depth;
            return depth >= _numbers.ReleaseDepth || _pinnedSeconds > PinnedSeconds || isPastMiddle;
        }

        /// <summary>Towards a point inside the exit, pulling sideways back into the line of the gap.</summary>
        private void Aim(MapPoint exit, MapPoint here)
        {
            MapPoint target = Inside(exit);
            double x = target.X - exit.X;
            double z = target.Z - exit.Z;
            if (Length(x, z) < Tiny)
            {
                x = target.X - here.X;
                z = target.Z - here.Z;
            }

            double length = Math.Max(Length(x, z), Tiny);
            x /= length;
            z /= length;
            double offX = here.X - exit.X;
            double offZ = here.Z - exit.Z;
            double along = offX * x + offZ * z;
            double sideX = offX - along * x;
            double sideZ = offZ - along * z;
            double side = Length(sideX, sideZ);
            _directionX = x;
            _directionZ = z;
            if (side < Tiny)
            {
                return;
            }

            double pull = _numbers.SideRatio * Math.Min(1, side / _numbers.SideDeadZone);
            double forward = Math.Sqrt(1 - pull * pull);
            _directionX = x * forward - sideX / side * pull;
            _directionZ = z * forward - sideZ / side * pull;
        }

        private MapPoint Inside(MapPoint exit)
        {
            double distance = _shore.Nearest(exit.X, exit.Z, out double nearX, out double nearZ);
            double reach = _shore.Contains(exit.X, exit.Z) ? -_numbers.TargetDepth : _numbers.TargetDepth;
            double scale = reach / (distance > 0 ? distance : 1);
            return new MapPoint(exit.X + (nearX - exit.X) * scale, exit.Z + (nearZ - exit.Z) * scale);
        }

        private MapPoint OnGripLine(MapPoint outside)
        {
            double distance = _shore.Nearest(outside.X, outside.Z, out double nearX, out double nearZ);
            double share = (distance - _numbers.CalmWidth) / distance;
            return new MapPoint(outside.X + (nearX - outside.X) * share, outside.Z + (nearZ - outside.Z) * share);
        }

        // Positive inside the shore, negative outside.
        private double DepthOf(MapPoint point)
        {
            double distance = _shore.Nearest(point.X, point.Z, out _, out _);
            return _shore.Contains(point.X, point.Z) ? distance : -distance;
        }

        private static double Length(double x, double z)
        {
            return Math.Sqrt(x * x + z * z);
        }
    }
}
