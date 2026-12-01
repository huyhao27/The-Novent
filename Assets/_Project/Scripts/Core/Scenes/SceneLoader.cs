using System;
using UnityEngine.SceneManagement;

namespace Novent.Core.Scenes
{
    /// <summary>
    /// The one place that loads gameplay scenes. Hosting a session, Novent.Net sets NetworkLoader so
    /// clients follow the host; otherwise (solo before a session, main menu) scenes load on this
    /// machine only.
    /// </summary>
    public sealed class SceneLoader
    {
        private readonly Action<string> _loadLocal;

        public SceneLoader() : this(name => SceneManager.LoadScene(name, LoadSceneMode.Single))
        {
        }

        /// <param name="loadLocal">Replaced in tests; the game uses SceneManager.LoadScene.</param>
        public SceneLoader(Action<string> loadLocal)
        {
            _loadLocal = loadLocal ?? throw new ArgumentNullException(nameof(loadLocal));
        }

        /// <summary>Set by Novent.Net while this machine hosts a session; null otherwise.</summary>
        public INetworkSceneLoader NetworkLoader { get; set; }

        /// <summary>Host or solo: loads for the whole session when one runs, else locally.</summary>
        public void Load(string sceneName)
        {
            if (NetworkLoader != null)
            {
                NetworkLoader.LoadForEveryone(sceneName);
                return;
            }
            _loadLocal(sceneName);
        }

        /// <summary>This machine only — e.g. back to the main menu after leaving a session.</summary>
        public void LoadLocal(string sceneName)
        {
            _loadLocal(sceneName);
        }
    }
}
