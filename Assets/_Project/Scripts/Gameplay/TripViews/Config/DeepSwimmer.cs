using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One kind of school passing far behind, or once in a while before, the belt.</summary>
    [Serializable]
    public struct DeepSwimmer
    {
        [Tooltip("L2 or L3 of the map file; empty = before everything.")]
        public string LayerId;
        public string SpeciesId;

        [Tooltip("Seconds between two schools.")]
        public Vector2 Pause;
        [Tooltip("The first school of a trip comes after this many seconds.")]
        public float FirstAfter;
        [Min(1)] public int MostSchools;

        [Tooltip("Animals of one school near Ember, in the middle and far out.")]
        public Vector2Int[] Counts;

        [Tooltip("u/s on screen.")]
        public float Speed;
        [Tooltip("Width of an animal, u.")]
        public float Size;
        [Range(0f, 2f)] public float Parallax;
        public Color Color;

        public bool IsInFront => string.IsNullOrEmpty(LayerId);

        public Vector2Int CountsIn(int area)
        {
            return Counts == null || Counts.Length == 0 ? Vector2Int.one : Counts[Mathf.Clamp(area, 0, Counts.Length - 1)];
        }
    }
}
