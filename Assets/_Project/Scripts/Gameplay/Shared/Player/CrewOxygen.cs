using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>Host snapshot of the tank and rescue timers for one trip member.</summary>
    public readonly struct CrewOxygen
    {
        public CrewOxygen(float oxygen, float bottleRestoreLeft, float suffocationSeconds, float protectionSeconds,
            string sceneId = null, Vector2 position = default, bool isSharing = false)
        {
            Oxygen = oxygen;
            BottleRestoreLeft = bottleRestoreLeft;
            SuffocationSeconds = suffocationSeconds;
            ProtectionSeconds = protectionSeconds;
            SceneId = sceneId;
            Position = position;
            IsSharing = isSharing;
        }

        public float Oxygen { get; }
        public float BottleRestoreLeft { get; }
        public float SuffocationSeconds { get; }
        public float ProtectionSeconds { get; }
        public string SceneId { get; }
        public Vector2 Position { get; }
        public bool IsSharing { get; }
    }
}
