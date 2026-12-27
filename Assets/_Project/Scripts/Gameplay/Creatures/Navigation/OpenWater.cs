using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Where a body fits in one space, and whether it can go straight somewhere.</summary>
    public sealed class OpenWater
    {
        private const float SampleStep = 0.4f;

        // Lets a body that touches a wall still go along it.
        private const float TouchAllowance = 0.05f;

        private const int FanSteps = 6;
        private const float FanStepRadians = Mathf.PI / FanSteps;

        private readonly IMapGeometry _geometry;
        private readonly MapOutline _shore;

        public OpenWater(IMapGeometry geometry)
        {
            _geometry = geometry;
            _shore = (geometry as MapGeometry)?.Boundary;
        }

        public bool Fits(Vector2 position, float radius)
        {
            return (_shore == null || _shore.Contains(position.x, position.y)) && _geometry.IsFree(position, radius);
        }

        /// <summary>The whole body can go straight from one point to the other.</summary>
        public bool IsClear(Vector2 from, Vector2 to, float radius)
        {
            var way = to - from;
            var samples = Mathf.CeilToInt(way.magnitude / SampleStep);
            for (var i = 1; i <= samples; i++)
            {
                if (!Fits(from + way * ((float)i / samples), radius - TouchAllowance))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Smallest turn, in radians, that leaves the way free for a distance; 0 when straight on is free or nothing is.
        /// </summary>
        /// <param name="direction">Unit direction it wants to go.</param>
        /// <param name="side">1 or -1: tries this side completely before the other; 0 = whichever needs the smaller turn.</param>
        public float TurnToClear(Vector2 from, Vector2 direction, float distance, float radius, float side)
        {
            if (side != 0f)
            {
                return TryFan(from, direction * distance, radius, side, out var turn)
                    || TryFan(from, direction * distance, radius, -side, out turn)
                    ? turn
                    : 0f;
            }
            for (var i = 0; i <= FanSteps; i++)
            {
                var turn = i * FanStepRadians;
                if (IsClear(from, from + Rotate(direction * distance, turn), radius))
                {
                    return turn;
                }
                if (IsClear(from, from + Rotate(direction * distance, -turn), radius))
                {
                    return -turn;
                }
            }
            return 0f;
        }

        public static Vector2 Rotate(Vector2 vector, float radians)
        {
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }

        private bool TryFan(Vector2 from, Vector2 way, float radius, float side, out float turn)
        {
            for (var i = 0; i <= FanSteps; i++)
            {
                turn = i * FanStepRadians * side;
                if (IsClear(from, from + Rotate(way, turn), radius))
                {
                    return true;
                }
            }
            turn = 0f;
            return false;
        }
    }
}
