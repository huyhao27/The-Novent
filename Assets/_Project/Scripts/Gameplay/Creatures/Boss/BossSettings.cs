using System;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Shape of the Scrapmaw fight that the tables do not hold. Distances in u.</summary>
    [Serializable]
    public sealed class BossSettings
    {
        [field: Tooltip("Body radius while coiled around the room core.")]
        [field: SerializeField, Min(0f)] public float NestRadius { get; private set; } = 1.8f;

        [field: Tooltip("Body radius once it left the nest.")]
        [field: SerializeField, Min(0f)] public float LooseRadius { get; private set; } = 1.4f;

        [field: Tooltip("Anchors sit in the wall; their targets are moved this far into the room so shots reach them.")]
        [field: SerializeField, Min(0f)] public float AnchorInset { get; private set; } = 0.5f;

        [field: Tooltip("Stops closing in at this distance between lunges.")]
        [field: SerializeField, Min(0f)] public float ChaseStopDistance { get; private set; } = 3f;

        [field: Tooltip("Room left between its body and the core's pillar when it goes around.")]
        [field: SerializeField, Min(0f)] public float PillarClearance { get; private set; } = 0.1f;

        [field: Tooltip("Where it appears after leaving the nest, from the room core: the door side.")]
        [field: SerializeField] public Vector2 NestExit { get; private set; } = new(-2.6f, 0f);

        [field: Tooltip("Where called Driftlife appear, from the room core.")]
        [field: SerializeField] public Vector2 SummonPoint { get; private set; } = new(-2.5f, 0f);

        [field: Tooltip("Seconds before the first attack of a phase.")]
        [field: SerializeField, Min(0f)] public float FirstAttackDelay { get; private set; } = 1f;

        [field: Tooltip("Seconds of phase 2 before the room core can discharge for the first time.")]
        [field: SerializeField, Min(0f)] public float FirstDischargeDelay { get; private set; } = 8f;
    }
}
