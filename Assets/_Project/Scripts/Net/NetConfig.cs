using Unity.Netcode;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>Netcode settings read when the launcher creates the NetworkManager. Lives at Resources/NetConfig.</summary>
    [CreateAssetMenu(fileName = "NetConfig", menuName = "Novent/Net Config")]
    public sealed class NetConfig : ScriptableObject
    {
        public const string ResourcesPath = "NetConfig";

        [Tooltip("Spawned by the host for every player that connects. Needs a NetworkObject. Empty = no avatar.")]
        [SerializeField] private GameObject _playerPrefab;

        [Tooltip("Spawned by the host when a session starts; holds the synced shared state (day…). Needs a NetworkObject.")]
        [SerializeField] private GameObject _worldStatePrefab;

        [Tooltip("Every networked prefab: Assets/DefaultNetworkPrefabs, which NGO keeps up to date as prefabs with a NetworkObject are added.")]
        [SerializeField] private NetworkPrefabsList _networkPrefabs;

        [Tooltip("Milliseconds per connection attempt when joining.")]
        [SerializeField] private int _connectTimeoutMs = 1000;

        [Tooltip("Attempts before a join reports Timeout. Total wait ≈ attempts × timeout.")]
        [SerializeField] private int _maxConnectAttempts = 10;

        [Tooltip("Seconds a joining client waits for the host's world data after connecting.")]
        [SerializeField] private float _sessionDataTimeoutSeconds = 10f;

        public GameObject PlayerPrefab => _playerPrefab;

        public GameObject WorldStatePrefab => _worldStatePrefab;

        public NetworkPrefabsList NetworkPrefabs => _networkPrefabs;

        public int ConnectTimeoutMs => _connectTimeoutMs;

        public int MaxConnectAttempts => _maxConnectAttempts;

        public float SessionDataTimeoutSeconds => _sessionDataTimeoutSeconds;
    }
}
