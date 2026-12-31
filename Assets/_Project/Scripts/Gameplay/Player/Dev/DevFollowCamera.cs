using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// Stand-in 2.5D camera (pitched 45°, no yaw so W stays screen-up) for Player test scenes,
    /// until the team camera task lands. Shakes on the local player's PlayerImpactEvent, so nothing
    /// that crashes needs a reference to the camera. Not for shipping scenes.
    /// </summary>
    public sealed class DevFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;

        [Tooltip("Downward tilt in degrees. 45 = the project's top-down view.")]
        [SerializeField, Range(10f, 90f)] private float _pitch = 45f;

        [Tooltip("Distance from the target along the view direction, u.")]
        [SerializeField, Min(1f)] private float _distance = 22f;

        [Tooltip("Time to catch up with the target, s. A little lag makes the inertia readable.")]
        [SerializeField, Min(0f)] private float _smoothTime = 0.12f;

        [Header("Impact shake")]
        [Tooltip("How long a shake lasts, s. It fades out over this time.")]
        [SerializeField, Min(0f)] private float _shakeDuration = 0.3f;

        [Tooltip("Shake size for the weakest counted crash and for a crash at Full Shake Speed, u.")]
        [SerializeField] private Vector2 _shakeAmplitudeRange = new(0.06f, 0.3f);

        [Tooltip("Impact speed that gives the biggest shake, u/s.")]
        [SerializeField, Min(0.1f)] private float _fullShakeSpeed = 8f;

        [Tooltip("Shake jitter speed, Hz.")]
        [SerializeField, Min(0f)] private float _shakeFrequency = 22f;

        private INetSession _session;
        private Vector3 _basePosition;
        private Vector3 _followVelocity;
        private float _shakeTimeLeft;
        private float _shakeAmplitude;

        public void SetTarget(Transform target)
        {
            _target = target;
            SnapToTarget();
        }

        private void Awake()
        {
            _session = Services.Get<INetSession>();
            _basePosition = transform.position;
        }

        private void OnEnable()
        {
            EventBus<PlayerImpactEvent>.Subscribe(HandleImpact);
        }

        private void OnDisable()
        {
            EventBus<PlayerImpactEvent>.Unsubscribe(HandleImpact);
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void HandleImpact(PlayerImpactEvent evt)
        {
            // Only my own crashes shake my screen; a teammate's crash is theirs to feel.
            if (evt.Player != _session.LocalPlayer)
            {
                return;
            }
            var strength = Mathf.Clamp01(evt.ImpactSpeed / _fullShakeSpeed);
            var amplitude = Mathf.Lerp(_shakeAmplitudeRange.x, _shakeAmplitudeRange.y, strength);
            _shakeAmplitude = Mathf.Max(amplitude, CurrentShakeAmplitude());
            _shakeTimeLeft = _shakeDuration;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }
            var rotation = Quaternion.Euler(_pitch, 0f, 0f);
            var desired = _target.position - rotation * Vector3.forward * _distance;
            _basePosition = Vector3.SmoothDamp(_basePosition, desired, ref _followVelocity, _smoothTime);
            transform.SetPositionAndRotation(_basePosition + ShakeOffset(rotation), rotation);
        }

        private Vector3 ShakeOffset(Quaternion rotation)
        {
            if (_shakeTimeLeft <= 0f)
            {
                return Vector3.zero;
            }
            _shakeTimeLeft -= Time.deltaTime;
            // Perlin noise instead of random per frame: the shake wobbles instead of flickering.
            var t = Time.time * _shakeFrequency;
            var x = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f;
            var y = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 2f;
            return rotation * new Vector3(x, y, 0f) * CurrentShakeAmplitude();
        }

        private float CurrentShakeAmplitude()
        {
            return _shakeDuration <= 0f ? 0f : _shakeAmplitude * Mathf.Clamp01(_shakeTimeLeft / _shakeDuration);
        }

        private void SnapToTarget()
        {
            if (_target == null)
            {
                return;
            }
            var rotation = Quaternion.Euler(_pitch, 0f, 0f);
            _basePosition = _target.position - rotation * Vector3.forward * _distance;
            transform.SetPositionAndRotation(_basePosition, rotation);
            _followVelocity = Vector3.zero;
        }
    }
}
