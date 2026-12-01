using Novent.Core.Scenes;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Novent.Net
{
    /// <summary>Host side: NGO scene management loads the scene here and on every client, late joiners included.</summary>
    public sealed class NgoSceneLoader : INetworkSceneLoader
    {
        private readonly NetworkManager _network;

        public NgoSceneLoader(NetworkManager network)
        {
            _network = network;
        }

        public void LoadForEveryone(string sceneName)
        {
            var status = _network.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogWarning($"[Net] Loading {sceneName} for everyone failed: {status}");
            }
        }
    }
}
