using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Flight tuning for the suit thruster. Defaults are GDD v0.5 §II.2.2 Flight and Movement, tier 0.
    /// Read every physics step, so edits in the Inspector apply during Play.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Player/Movement Config", fileName = "PlayerMovementConfig")]
    public sealed class PlayerMovementConfig : ScriptableObject
    {
        [Tooltip("Top flight speed along the thrust direction, u/s. Diagonals are not faster. GDD: 6.0 (reached in 0.33 s).")]
        [SerializeField, Min(0f)] private float _maxSpeed = 6f;

        [Tooltip("Acceleration toward the thrust direction while a move key is held, u/s². GDD: 18.")]
        [SerializeField, Min(0f)] private float _acceleration = 18f;

        [Tooltip("Acceleration multiplier when thrusting against the current drift, so reversing feels snappy. GDD: 1.5.")]
        [SerializeField, Min(1f)] private float _reverseAccelerationMultiplier = 1.5f;

        [Tooltip("Natural slow-down with no input (friction), u/s². GDD: 12 → stops in 0.5 s, slides 1.5 u from top speed.")]
        [SerializeField, Min(0f)] private float _friction = 12f;

        [Tooltip("Slow-down while Brake is held, u/s². Overrides thrust. GDD: 36 → stops in 0.17 s, slides 0.5 u.")]
        [SerializeField, Min(0f)] private float _brakeDeceleration = 36f;

        // Space feel (launch kick, engine spool-up, long drift). Defaults switch it all off, which keeps
        // the GDD v0.5 instant-response flight; a config asset opts in.
        [Header("Launch (starting from rest)")]
        [Tooltip("Speed kick added the moment thrust starts from (near) rest, u/s. 0 = no kick. Also fires the launch smoke event.")]
        [SerializeField, Min(0f)] private float _launchImpulse;

        [Tooltip("Thrust counts as a launch only when slower than this, u/s.")]
        [SerializeField, Min(0f)] private float _launchMaxSpeed = 0.5f;

        [Header("Engine spool-up")]
        [Tooltip("Share of Acceleration available the moment thrust starts (0–1). 1 = full thrust at once (GDD).")]
        [SerializeField, Range(0.05f, 1f)] private float _launchAccelerationScale = 1f;

        [Tooltip("Time of continuous thrust to reach full Acceleration, s. 0 = no spool-up. Thrust that starts while " +
                 "already moving begins part-way, in proportion to speed / MaxSpeed.")]
        [SerializeField, Min(0f)] private float _accelerationRampTime;

        [Header("Drift (no input)")]
        [Tooltip("Velocity-proportional slow-down while drifting, 1/s: speed loses this share per second on top of " +
                 "Friction, giving a long, fading slide. 0 = off (GDD).")]
        [SerializeField, Min(0f)] private float _driftDrag;

        [Header("Impact")]
        [Tooltip("Speed into a surface needed to count as a crash (tumble + camera shake), u/s. Slower touches just slide.")]
        [SerializeField, Min(0f)] private float _impactMinSpeed = 4f;

        [Tooltip("Minimum time between two crashes, s, so grinding along a wall does not re-trigger.")]
        [SerializeField, Min(0f)] private float _impactCooldown = 0.6f;

        [Tooltip("Share of the into-surface speed bounced back on a crash (0–1). 0 = stop dead and slide (GDD).")]
        [SerializeField, Range(0f, 1f)] private float _impactBounce;

        [Header("Input")]
        [Tooltip("Snap move input to the nearest of 8 directions. Keyboard is already 8-way; turn off for analog sticks.")]
        [SerializeField] private bool _snapToEightDirections = true;

        [Tooltip("Move input shorter than this counts as no input (0–1 stick length).")]
        [SerializeField, Range(0f, 0.9f)] private float _inputDeadZone = 0.2f;

        public float MaxSpeed => _maxSpeed;
        public float Acceleration => _acceleration;
        public float ReverseAccelerationMultiplier => _reverseAccelerationMultiplier;
        public float Friction => _friction;
        public float BrakeDeceleration => _brakeDeceleration;
        public float LaunchImpulse => _launchImpulse;
        public float LaunchMaxSpeed => _launchMaxSpeed;
        public float LaunchAccelerationScale => _launchAccelerationScale;
        public float AccelerationRampTime => _accelerationRampTime;
        public float DriftDrag => _driftDrag;
        public float ImpactMinSpeed => _impactMinSpeed;
        public float ImpactCooldown => _impactCooldown;
        public float ImpactBounce => _impactBounce;
        public bool SnapToEightDirections => _snapToEightDirections;
        public float InputDeadZone => _inputDeadZone;
    }
}
