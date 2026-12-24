using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One background layer: pieces scattered on a grid, moving slower than the play plane.</summary>
    [Serializable]
    public struct DepthLayer
    {
        [Tooltip("Catalog id; its states are A, B, C…")]
        public string ArtId;
        [Min(1)] public int Variants;

        [Tooltip("Every cell of this size holds at most one piece, u.")]
        [Min(1f)] public float CellSize;

        [Tooltip("Chance of a piece per cell beside the station and at the far end of the belt.")]
        [Range(0f, 1f)] public float NearDensity;
        [Range(0f, 1f)] public float FarDensity;

        [Tooltip("1 moves with the map, 0 stands still on screen.")]
        [Range(0f, 1f)] public float Parallax;
        public float MinHeight;
        public float MaxHeight;
        [Min(0.01f)] public float MinScale;
        [Min(0.01f)] public float MaxScale;
        public Color Tint;

        [Tooltip("How far a piece drifts around its place, u.")]
        [Min(0f)] public float Drift;
    }
}
