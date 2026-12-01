using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// Drives a test 3D model under a PlayerMotor: Fly while thrusting, Brake while sliding to a stop
    /// (input released or Brake held), Idle once stopped, a one-shot tumble on a crash; turns the model
    /// toward the flight direction. Reacts only to movement events, like a real view would.
    /// Temp/test scenes only, until the real player visuals exist.
    /// </summary>
    [RequireComponent(typeof(DevClipPreview))]
    public sealed class DevModelFlightView : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField, Min(0)] private int _idleClipIndex;
        [SerializeField, Min(0)] private int _flyClipIndex = 2;
        [SerializeField, Min(0)] private int _brakeClipIndex = 4;

        [Tooltip("Clip played once on a crash (PlayerImpactEvent), then back to the flight clip.")]
        [SerializeField, Min(0)] private int _impactClipIndex = 3;

        [Tooltip("How fast the model turns toward the flight direction, degrees/s.")]
        [SerializeField, Min(0f)] private float _turnSpeed = 720f;

        [Tooltip("Below this speed the model keeps its last heading, u/s.")]
        [SerializeField, Min(0f)] private float _minTurnSpeed = 0.3f;

        private DevClipPreview _clips;
        private PlayerMovementState _lastState = PlayerMovementState.Idle;
        private float _impactTimeLeft;

        private void Awake()
        {
            _clips = GetComponent<DevClipPreview>();
        }

        private void OnEnable()
        {
            EventBus<PlayerMovementStateChangedEvent>.Subscribe(HandleMovementStateChanged);
            EventBus<PlayerImpactEvent>.Subscribe(HandleImpact);
        }

        private void OnDisable()
        {
            EventBus<PlayerMovementStateChangedEvent>.Unsubscribe(HandleMovementStateChanged);
            EventBus<PlayerImpactEvent>.Unsubscribe(HandleImpact);
        }

        private void HandleMovementStateChanged(PlayerMovementStateChangedEvent evt)
        {
            if (!IsMine(evt.Player))
            {
                return;
            }
            _lastState = evt.Current;
            // The crash tumble plays to the end; the latest state is picked up when it finishes.
            if (_impactTimeLeft <= 0f)
            {
                _clips.Play(ClipFor(evt.Current));
            }
        }

        private void HandleImpact(PlayerImpactEvent evt)
        {
            if (!IsMine(evt.Player))
            {
                return;
            }
            _clips.Play(_impactClipIndex);
            _impactTimeLeft = _clips.GetClipLength(_impactClipIndex);
        }

        private void Update()
        {
            if (_impactTimeLeft <= 0f)
            {
                return;
            }
            _impactTimeLeft -= Time.deltaTime;
            if (_impactTimeLeft <= 0f)
            {
                _clips.Play(ClipFor(_lastState));
            }
        }

        private bool IsMine(PlayerId player)
        {
            return _motor != null && _motor.Model != null && player == _motor.Model.Owner;
        }

        private int ClipFor(PlayerMovementState state)
        {
            switch (state)
            {
                case PlayerMovementState.Thrusting:
                    return _flyClipIndex;
                case PlayerMovementState.Drifting:
                case PlayerMovementState.Braking:
                    return _brakeClipIndex;
                default:
                    return _idleClipIndex;
            }
        }

        private void LateUpdate()
        {
            if (_motor == null || _motor.Model == null)
            {
                return;
            }
            var velocity = _motor.Model.Velocity;
            if (velocity.sqrMagnitude < _minTurnSpeed * _minTurnSpeed)
            {
                return;
            }
            var target = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.y), Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * Time.deltaTime);
        }
    }
}
