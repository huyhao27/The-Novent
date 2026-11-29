using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// Greybox launch puff: a burst of smoke blown out behind the player when it launches from rest.
    /// Stand-in until the real VFX lands; it only listens to PlayerLaunchedEvent, so swapping it out
    /// touches no movement code. Random spread is cosmetic and local, so UnityEngine.Random is fine here.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class DevLaunchSmoke : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;

        [SerializeField, Min(1)] private int _burstCount = 36;

        [Tooltip("Puff speed away from the thrust direction, u/s.")]
        [SerializeField, Min(0f)] private float _puffSpeed = 3f;

        [Tooltip("Half-angle of the cone the puffs spread in, degrees.")]
        [SerializeField, Range(0f, 90f)] private float _spreadAngle = 40f;

        [Tooltip("How far behind the player centre the smoke appears, u.")]
        [SerializeField, Min(0f)] private float _backOffset = 0.35f;

        [SerializeField] private Vector2 _lifetimeRange = new(0.8f, 1.4f);
        [SerializeField] private Vector2 _sizeRange = new(0.25f, 0.5f);
        [SerializeField] private Color _smokeColor = new(0.85f, 0.87f, 0.92f, 0.75f);

        private ParticleSystem _particles;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            ConfigureParticles();
        }

        private void OnEnable()
        {
            EventBus<PlayerLaunchedEvent>.Subscribe(HandleLaunched);
        }

        private void OnDisable()
        {
            EventBus<PlayerLaunchedEvent>.Unsubscribe(HandleLaunched);
        }

        private void HandleLaunched(PlayerLaunchedEvent evt)
        {
            if (_motor == null || _motor.Model == null || evt.Player != _motor.Model.Owner)
            {
                return;
            }

            var back = new Vector3(-evt.Direction.x, 0f, -evt.Direction.y);
            var origin = _motor.transform.position + back * _backOffset;
            var emit = new ParticleSystem.EmitParams();
            for (var i = 0; i < _burstCount; i++)
            {
                var spread = Quaternion.Euler(Random.Range(-10f, 25f), Random.Range(-_spreadAngle, _spreadAngle), 0f);
                emit.position = origin + Random.insideUnitSphere * 0.12f;
                emit.velocity = spread * back * (_puffSpeed * Random.Range(0.4f, 1f));
                emit.startLifetime = Random.Range(_lifetimeRange.x, _lifetimeRange.y);
                emit.startSize = Random.Range(_sizeRange.x, _sizeRange.y);
                _particles.Emit(emit, 1);
            }
        }

        private void ConfigureParticles()
        {
            var main = _particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = _smokeColor;
            main.gravityModifier = 0f;
            main.maxParticles = Mathf.Max(main.maxParticles, _burstCount * 4);

            var emission = _particles.emission;
            emission.enabled = false;

            var shape = _particles.shape;
            shape.enabled = false;

            // Puffs slow down and swell as they thin out.
            var limit = _particles.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 2.5f;

            var size = _particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2f));

            var color = _particles.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }
    }
}
