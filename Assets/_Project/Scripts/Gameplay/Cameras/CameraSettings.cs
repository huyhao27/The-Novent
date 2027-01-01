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

        // GD-184, desktop. Travel may be lengthened to respect both speed limits.
        [Min(0.01f)] public float FilmZoomRate = 1.5f;
        [Min(0.01f)] public float FilmPanRate = 0.35f;
        [Min(0.01f)] public float FilmSkipReturn = 0.3f;
        [Min(0.01f)] public float FilmPlaceTravel = 1.4f;
        [Min(0.01f)] public float FilmBossTravel = 1.2f;
        [Min(0f)] public float FilmBossLock = 1f;
        [Min(0f)] public float FilmHold = 2f;
        [Min(0f)] public float FilmPlaceReady = 1f;
        [Min(0f)] public float FilmPlaceCooldown = 60f;
        [Min(0f)] public float FilmDiscoveryRange = 15f;
        [Min(0f)] public float FilmChaseRange = 8f;
        [Min(0f)] public float FilmAirlockRange = 15f;
        [Min(1f)] public float FilmPlaceSize = 7f;
        [Min(1f)] public float FilmBossSize = 4.8f;
        [Min(0f)] public float FilmBossHeight = 0.8f;
        [Min(0.01f)] public float FilmBodySearchStep = 0.2f;
        [Min(0f)] public float FilmBodySearchInset = 1f;
        [Min(0f)] public float FilmBodyBlockingPenalty = 1.8f;
        [Min(0f)] public float FilmBossSlowSeconds = 0.6f;
        [Range(0f, 1f)] public float FilmBossSlowRate = 0.4f;
        [Min(0f)] public float FilmBossFallStarts = 0.42f;
        [Min(0.01f)] public float FilmBossFallTravel = 0.63f;
        [Min(0f)] public float FilmBossFallWait = 1f;
        [Range(0f, 90f)] public float FilmBossFallTilt = 90f;
        [Range(0f, 0.5f)] public float FilmBarShare = 0.09f;
        [Range(0f, 0.5f)] public float FilmTitleBottomShare = 0.14f;
        [Range(0f, 1f)] public float FilmTitleHeightShare = 34f / 1080f;
        [Range(0f, 0.5f)] public float FilmFeetTop = 0.31f;
        [Range(0f, 0.5f)] public float FilmFeetBottom = 0.39f;
        [Range(0f, 0.5f)] public float FilmFeetMargin = 0.15f;
        [Range(0f, 0.5f)] public float FilmReturnEdge = 0.45f;

        [Min(0.01f)] public float DialogueTravel = 0.9f;
        [Range(0.01f, 1f)] public float DialogueSizeRatio = 4.8f / 5.7f;
        [Min(0.01f)] public float DialogueOffsetTime = 0.125f;
        [Min(0.01f)] public float DialogueMaxStep = 0.1f;

        public CapturePullSettings Capture = new();
    }
}
