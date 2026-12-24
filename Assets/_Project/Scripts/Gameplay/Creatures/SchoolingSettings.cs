using System;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Places of a school behind its leader, in multiples of the species' SeparationDistance: two
    /// widening files with a personal offset, so nobody swims in a straight queue.
    /// </summary>
    [Serializable]
    public sealed class SchoolingSettings
    {
        [field: Tooltip("Distance behind the leader of the first pair.")]
        [field: SerializeField] public float FirstRow { get; private set; } = 0.35f;

        [field: Tooltip("Further back for every next pair.")]
        [field: SerializeField] public float RowStep { get; private set; } = 0.55f;

        [field: Tooltip("Sideways distance of the first pair; grows with the square root of the pair.")]
        [field: SerializeField] public float FileOffset { get; private set; } = 0.7f;

        [field: Tooltip("How far a personal place may differ forward and back.")]
        [field: SerializeField] public float ScatterAlong { get; private set; } = 0.6f;

        [field: Tooltip("How far a personal place may differ sideways.")]
        [field: SerializeField] public float ScatterAcross { get; private set; } = 0.7f;

        [field: Tooltip("Farther from its place than this share of GroupRadius an animal is lost and swims straight back.")]
        [field: SerializeField, Range(0f, 1f)] public float LostShare { get; private set; } = 0.6f;

        [field: Tooltip("Speed change per u of falling behind or getting ahead.")]
        [field: SerializeField, Min(0f)] public float CatchUpPerUnit { get; private set; } = 0.6f;

        [field: Tooltip("Slowest share of calm speed while waiting for the others.")]
        [field: SerializeField, Min(0f)] public float MinPace { get; private set; } = 0.3f;

        [field: Tooltip("Fastest share of calm speed while catching up.")]
        [field: SerializeField, Min(0f)] public float MaxPace { get; private set; } = 1.4f;
    }
}
