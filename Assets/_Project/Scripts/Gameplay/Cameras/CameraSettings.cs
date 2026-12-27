using System;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Feel numbers of the game camera.</summary>
    [Serializable]
    public sealed class CameraSettings
    {
        [Tooltip("Half of the view height, u.")]
        [Min(1f)] public float Size = 6.5f;

        [Tooltip("Seconds the camera needs to catch up.")]
        [Min(0f)] public float SmoothTime = 0.25f;

        [Tooltip("The target moves this far from the middle before the camera follows, u on the plane.")]
        [Min(0f)] public float DeadZone = 1f;

        [Tooltip("Seconds the slide towards the aim takes.")]
        [Min(0f)] public float LookAheadTime = 0.45f;

        [Tooltip("Wider screens get bars at the sides, so nobody sees more of the map. 2.4 fits 21:9.")]
        [Min(1f)] public float MaxAspect = 2.4f;

        [Tooltip("Distance from the focus point back to the camera; only needs to clear every object.")]
        [Min(1f)] public float Distance = 80f;

        [Tooltip("Multiplies every shake and kick; 0 turns them off.")]
        [Range(0f, 1f)] public float ShakeScale = 1f;

        public CapturePullSettings Capture = new();
    }
}
