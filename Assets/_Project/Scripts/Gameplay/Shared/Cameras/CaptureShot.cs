using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>A creature in the local player's beam, as the camera needs to know it.</summary>
    public readonly struct CaptureShot
    {
        public CaptureShot(string creatureId, Vector2 player, Vector2 creature, float progress, bool isSlipping, bool isThreatened)
        {
            CreatureId = creatureId;
            Player = player;
            Creature = creature;
            Progress = progress;
            IsSlipping = isSlipping;
            IsThreatened = isThreatened;
        }

        public string CreatureId { get; }

        public Vector2 Player { get; }

        public Vector2 Creature { get; }

        /// <summary>0–1.</summary>
        public float Progress { get; }

        public bool IsSlipping { get; }

        /// <summary>Something attacks from the edge of the screen, which a close view would hide.</summary>
        public bool IsThreatened { get; }
    }
}
