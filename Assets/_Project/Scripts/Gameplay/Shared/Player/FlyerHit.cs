using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>One hit on a flyer. Zero fields mean "does not do that".</summary>
    public struct FlyerHit
    {
        public string SourceId;

        /// <summary>True for map hazards, false for creatures; the suit reduces both.</summary>
        public bool IsHazard;
        public float OxygenDamage;
        public Vector2 PushVelocity;
        public float PushSeconds;
        public float StunSeconds;
        public float InvulnerableSeconds;
        public bool InterruptsInteraction;
        public bool InterruptsMining;
        public bool InterruptsCapture;
    }
}
