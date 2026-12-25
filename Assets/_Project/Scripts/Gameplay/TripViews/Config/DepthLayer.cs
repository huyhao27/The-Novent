using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The pictures of one background layer, scattered on a grid. Its depth and speed come from the map file.</summary>
    [Serializable]
    public struct DepthLayer
    {
        [Tooltip("Catalog id; its states are A, B, C…")]
        public string ArtId;
        [Min(1)] public int Variants;
        [Tooltip("Every cell holds at most one piece, u. Cells shrink on their own when the map asks for more cover.")]
        [Min(1f)] public float CellSize;
        [Tooltip("Chance of a piece per cell beside the station and at the far end of the belt; used only when the map gives no coverage.")]
        [Range(0f, 1f)] public float NearDensity;
        [Range(0f, 1f)] public float FarDensity;
        [Min(0.01f)] public float MinScale;
        [Min(0.01f)] public float MaxScale;
        public Color Tint;
    }
}
