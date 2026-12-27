using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One loose piece of wreckage drifting below the belt.</summary>
    public struct DriftingPiece
    {
        public Vector2Int Cell;

        /// <summary>Depth column of its place, counted from Ember.</summary>
        public int Area;

        /// <summary>Plane point of its middle as the camera sees it now, at its height.</summary>
        public Vector2 Position;

        public float Height;

        /// <summary>Degrees counter-clockwise on screen.</summary>
        public float Tilt;

        /// <summary>0–1: which picture it has.</summary>
        public float ArtShare;

        /// <summary>Reach for shadows falling on it, u; set once its picture is known.</summary>
        public float Radius;
    }
}
