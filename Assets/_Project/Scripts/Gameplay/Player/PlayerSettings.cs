using System;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Feel of the player that is not in the design tables.</summary>
    [Serializable]
    public sealed class PlayerSettings
    {
        [Tooltip("Seconds the body keeps facing the pointer after the last tool use.")]
        [SerializeField, Min(0f)] private float _aimHoldSeconds = 0.4f;

        [Tooltip("Degrees per second; 1200 is half a turn in 0.15 s.")]
        [SerializeField, Min(1f)] private float _turnSpeed = 1200f;

        [Tooltip("Seconds a dash press is remembered while the dash is not ready yet.")]
        [SerializeField, Min(0f)] private float _dashBufferSeconds = 0.12f;

        [Tooltip("How deep in a solid (u) still counts as touching it, not being stuck.")]
        [SerializeField, Min(0f)] private float _stuckDepth = 0.02f;

        [Tooltip("Maximum thrust speed as a fraction of normal while suffocating (GDD 2.3.2).")]
        [SerializeField, Range(0f, 1f)] private float _suffocationSpeed = 0.4f;

        [Tooltip("Maximum speed as a fraction of normal when two players tow the same pod (GDD 2.4).")]
        [SerializeField, Range(0f, 1f)] private float _sharedTowSpeed = 0.80f;

        public float SharedTowSpeed => _sharedTowSpeed;

        public float SuffocationSpeed => _suffocationSpeed;

        public float AimHoldSeconds => _aimHoldSeconds;

        public float TurnSpeed => _turnSpeed;

        public float DashBufferSeconds => _dashBufferSeconds;

        public float StuckDepth => _stuckDepth;
    }
}
