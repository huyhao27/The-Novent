using Novent.Core;
using Novent.Gameplay.Shared.Input;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Novent.Net.Dev
{
    /// <summary>
    /// Placeholder player for the Net test scene: the owner moves it with the game input; position
    /// reaches the others through an owner-authority NetworkTransform (an avatar is per-player state).
    /// </summary>
    public sealed class DevNetAvatar : NetworkBehaviour
    {
        [Tooltip("Units per second.")]
        [SerializeField] private float _speed = 6f;

        [SerializeField] private Renderer _body;

        private IGameInput _input;

        public override void OnNetworkSpawn()
        {
            Services.TryGet(out _input);
            if (_body != null)
            {
                // Same color on every machine for the same player, so testers can tell who is who.
                _body.material.color = Color.HSVToRGB((OwnerClientId * 0.27f) % 1f, 0.7f, 0.9f);
            }
            name = $"Avatar {OwnerClientId}";
            SceneManager.activeSceneChanged += HandleSceneChanged;
            ShowOnlyIn(SceneManager.GetActiveScene());
        }

        public override void OnNetworkDespawn()
        {
            SceneManager.activeSceneChanged -= HandleSceneChanged;
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner || _input == null)
            {
                return;
            }
            var move = _input.Move;
            transform.position += new Vector3(move.x, 0f, move.y) * (_speed * Time.deltaTime);
        }

        private void HandleSceneChanged(Scene previous, Scene current) => ShowOnlyIn(current);

        // Every session spawns one, but the real scenes draw their own characters.
        private void ShowOnlyIn(Scene scene)
        {
            if (_body != null)
            {
                _body.enabled = scene.path.Contains("/Scenes/Dev/");
            }
        }
    }
}
