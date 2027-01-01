using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>One player as the other machines need to see them, sent many times a second.</summary>
    public struct CrewSample
    {
        public ulong Player;
        public int TripIndex;
        public byte Character;
        /// <summary>Scene id outside, GameScene name on foot, empty when nowhere. Only the same place is drawn.</summary>
        public string Place;
        public bool IsFlying;
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Facing;
        public Vector2 Aim;
        public bool IsAiming;
        public FlyerState State;
        public bool CanInteract;
        public bool IsDashing;
        public bool IsDrilling;
        public bool HasDrillBitten;
        public bool IsInvulnerable;
        public float Oxygen;
        public float MaxOxygen;
        public string Tool;
        public byte ToolLevel;
        public string TowedPod;
        public float StepRate;
        public string StationRoom;
        public bool IsRecalling;
        public byte RecallCancellations;
        public float RecallProgress;

        /// <summary>When the host received it, in its own real time. Not sent; 0 everywhere else.</summary>
        public float HeardAt;
    }
}
