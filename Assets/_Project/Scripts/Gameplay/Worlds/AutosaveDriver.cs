using UnityEngine;

namespace Novent.Gameplay.Worlds
{
    /// <summary>Writes pending checkpoints once at the end of a frame, and before the game closes.</summary>
    public sealed class AutosaveDriver : MonoBehaviour
    {
        private AutosaveQueue _queue;

        public static AutosaveDriver Create(AutosaveQueue queue)
        {
            var root = new GameObject("[Autosave]");
            DontDestroyOnLoad(root);
            var driver = root.AddComponent<AutosaveDriver>();
            driver._queue = queue;
            return driver;
        }

        private void LateUpdate()
        {
            _queue?.Flush();
        }

        private void OnApplicationQuit()
        {
            _queue?.Flush();
        }
    }
}
