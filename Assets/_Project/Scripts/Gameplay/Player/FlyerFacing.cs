using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Where the body looks: along the flight, at the pointer only while a tool is used and shortly
    /// after. Standing still keeps the last direction. Shots read the pointer, never this.
    /// </summary>
    public sealed class FlyerFacing
    {
        private const float Tiny = 1e-6f;

        private readonly PlayerSettings _settings;

        private int _aimSteps;

        public FlyerFacing(PlayerSettings settings)
        {
            _settings = settings;
        }

        public Vector2 Direction { get; private set; } = Vector2.right;

        public void Reset(float degrees)
        {
            _aimSteps = 0;
            Direction = FromRadians(degrees * Mathf.Deg2Rad);
        }

        /// <param name="aim">From the body to the pointer; zero when there is no pointer.</param>
        public void Step(bool isUsingTool, Vector2 aim, Vector2 steer, float deltaTime)
        {
            _aimSteps = isUsingTool
                ? StepCount.Of(_settings.AimHoldSeconds, deltaTime)
                : Mathf.Max(0, _aimSteps - 1);
            var wanted = _aimSteps > 0 && aim.sqrMagnitude > Tiny * Tiny ? aim : steer;
            if (wanted.sqrMagnitude <= Tiny * Tiny)
            {
                return;
            }
            var current = Mathf.Atan2(Direction.y, Direction.x);
            var turn = Mathf.DeltaAngle(current * Mathf.Rad2Deg, Mathf.Atan2(wanted.y, wanted.x) * Mathf.Rad2Deg);
            var limit = _settings.TurnSpeed * deltaTime;
            Direction = FromRadians(current + Mathf.Clamp(turn, -limit, limit) * Mathf.Deg2Rad);
        }

        private static Vector2 FromRadians(float angle)
        {
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
