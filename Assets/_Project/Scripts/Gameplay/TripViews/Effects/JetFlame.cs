using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The stream out of a flyer's thruster: longer while speeding up, dying down when let go.</summary>
    public sealed class JetFlame
    {
        private const float Flying = 1f;
        private const float Boosting = 2f;
        private const float Dashing = 2.8f;
        private const float StretchSeconds = 0.08f;
        private const float RiseSeconds = 0.06f;
        private const float FadeSeconds = 0.2f;
        private const float LagSeconds = 0.15f;
        private const float StartStrength = 0.4f;
        private const float Turn = 4f;
        private const float CalmTurn = 1.5f;

        public float Strength { get; private set; }

        /// <summary>Times the usual length.</summary>
        public float Stretch { get; private set; }

        public float Turns { get; private set; }

        /// <summary>Where it pointed a moment ago; the tail still goes there.</summary>
        public Vector2 Lag { get; private set; }

        /// <param name="direction">Of flight, length 1.</param>
        public void Step(Vector2 direction, bool isPushing, bool isBoosting, bool isDashing, bool isCalm, float deltaTime)
        {
            Turns += deltaTime * (isCalm ? CalmTurn : Turn);
            if (!isPushing)
            {
                Strength = Mathf.Max(0f, Strength - deltaTime / FadeSeconds);
                return;
            }

            var isNew = Strength <= 0f;
            var goal = isDashing ? Dashing : isBoosting ? Boosting : Flying;
            var snaps = isNew || isDashing;
            Stretch = Mathf.Lerp(Stretch, goal, snaps ? 1f : deltaTime / StretchSeconds);
            Lag = Vector2.Lerp(Lag, -direction, snaps ? 1f : deltaTime / LagSeconds);
            Strength = Mathf.Min(1f, Strength + deltaTime / RiseSeconds + (isNew ? StartStrength : 0f));
        }
    }
}
