using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Something worn that hangs and swings: left behind when the place it hangs from speeds up or stops.
    /// A port of lacTreo in web 164 nhan-vat/dong-tac.mjs.
    /// </summary>
    public sealed class HangSpring
    {
        // rad/s of swing per u/s the hanging point changes by.
        private const float PushFlat = 2.6f;
        private const float PushDown = 0.9f;
        private const float StepsPerSecond = 120f;

        private Vector3 _at;
        private Vector3 _velocity;
        private int _seen;
        private float _back, _side, _backSpeed, _sideSpeed;

        /// <summary>The hanging point jumped: nothing to push from.</summary>
        public void Reset()
        {
            _seen = 0;
            _back = _side = _backSpeed = _sideSpeed = 0f;
        }

        /// <summary>Where it hangs from this frame, and the way its wearer faces.</summary>
        public void Push(Vector3 at, Vector3 forward, Vector3 right, float deltaTime, float strength)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_seen > 0)
            {
                var velocity = (at - _at) / deltaTime;
                if (_seen > 1)
                {
                    var change = velocity - _velocity;
                    Kick((Vector3.Dot(change, forward) * PushFlat + change.y * PushDown) * strength,
                        Vector3.Dot(change, right) * PushFlat * strength);
                }
                _velocity = velocity;
            }

            _at = at;
            _seen = Mathf.Min(2, _seen + 1);
        }

        public void Kick(float back, float side)
        {
            _backSpeed += back;
            _sideSpeed += side;
        }

        /// <param name="rate">Swings a second.</param>
        /// <param name="damping">Under 1 it overshoots before it settles.</param>
        /// <param name="most">Degrees either way; hitting them knocks it back.</param>
        /// <returns>Degrees: x swung back, y swung to the left.</returns>
        public Vector2 Step(float rate, float damping, float most, float deltaTime)
        {
            Swing(ref _back, ref _backSpeed, rate, damping, deltaTime);
            Swing(ref _side, ref _sideSpeed, rate, damping, deltaTime);
            var limit = most * Mathf.Deg2Rad;
            Stop(ref _back, ref _backSpeed, limit);
            Stop(ref _side, ref _sideSpeed, limit);
            return new Vector2(_back, _side) * Mathf.Rad2Deg;
        }

        private static void Swing(ref float x, ref float speed, float rate, float damping, float deltaTime)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime * StepsPerSecond - 1e-4f));
            var w = 2f * Mathf.PI * rate;
            var step = deltaTime / steps;
            for (var i = 0; i < steps; i++)
            {
                speed += (-w * w * x - 2f * damping * w * speed) * step;
                x += speed * step;
            }
        }

        private static void Stop(ref float x, ref float speed, float limit)
        {
            if (Mathf.Abs(x) > limit)
            {
                x = Mathf.Clamp(x, -limit, limit);
                speed *= -0.2f;
            }
        }
    }
}
