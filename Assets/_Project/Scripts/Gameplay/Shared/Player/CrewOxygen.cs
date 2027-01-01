using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>Host snapshot of the tank and rescue timers for one trip member.</summary>
    public readonly struct CrewOxygen
    {
        /// <summary>A player the host has not heard for this long keeps their tank and clock as they are.</summary>
        public const float SilenceSeconds = 1f;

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
