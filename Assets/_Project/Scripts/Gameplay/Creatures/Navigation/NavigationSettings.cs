using System;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// How Driftlife find their way around solids. How long they stay stuck before trying something else
    /// is per species in CreatureMovement.csv.
    /// </summary>
    [Serializable]
    public sealed class NavigationSettings
    {
        [field: Tooltip("Looks for a clear way this often, s.")]
        [field: SerializeField, Min(0f)] public float LookSeconds { get; private set; } = 0.2f;

        [field: Tooltip("Without a goal to find a path to, it turns away from what is this close ahead of its body, u.")]
        [field: SerializeField, Min(0f)] public float LookAhead { get; private set; } = 1.2f;

        [field: Tooltip("Covered less than this share of what it wanted to = blocked.")]
        [field: SerializeField, Range(0f, 1f)] public float BlockedShare { get; private set; } = 0.3f;

        [field: Header("Paths")]
        [field: Tooltip("A path keeps this much more air than the body needs, u.")]
        [field: SerializeField, Min(0f)] public float PathClearance { get; private set; } = 0.12f;

        [field: Tooltip("Finds a new path when the goal moved farther than this, u.")]
        [field: SerializeField, Min(0f)] public float GoalShift { get; private set; } = 1.5f;

        [field: Tooltip("Close enough to a point of the path to go on to the next, u.")]
        [field: SerializeField, Min(0f)] public float PointArrival { get; private set; } = 0.3f;

        [field: Tooltip("A search gives up after this many 1 u cells and takes the way that came closest.")]
        [field: SerializeField, Min(1)] public int SearchLimit { get; private set; } = 1400;

        [field: Tooltip("Cost of the previous path's cells: below 1 it stays on the side it chose instead of dithering.")]
        [field: SerializeField, Range(0.01f, 1f)] public float SameWayCost { get; private set; } = 0.7f;

        [field: Tooltip("Cost of the previous path's cells after it got stuck there, so it tries the other side.")]
        [field: SerializeField, Min(1f)] public float StuckWayCost { get; private set; } = 6f;
    }
}
