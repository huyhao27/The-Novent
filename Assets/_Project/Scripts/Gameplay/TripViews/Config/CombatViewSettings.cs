using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Lines, rings and shakes of tools and attacks.</summary>
    [Serializable]
    public sealed class CombatViewSettings
    {
        [Header("Warnings")]
        [Tooltip("Outline width while an attack is wound up and while it hurts, u.")]
        public float WarningWidth = 0.06f;
        public float ActiveWidth = 0.12f;
        [Range(0f, 1f)] public float WarningAlpha = 0.55f;
        [Tooltip("In this last share of the warning the outline blinks.")]
        [Range(0f, 1f)] public float BlinkShare = 0.25f;
        public float BlinkRate = 12f;

        [Header("Tools")]
        public float AimAlpha = 0.35f;
        public float AimWidth = 0.03f;
        [Tooltip("Length of a shot's streak when it hits nothing, u.")]
        public float TracerLength = 3.2f;
        [Tooltip("The hand the tool sits in, u above the play plane.")]
        public float HandHeight = 0.74f;
        [Tooltip("Length of a held tool from the hand to its tip, u.")]
        public float ToolLength = 0.36f;
        public float TargetRingPadding = 0.2f;
        public float TargetRingWidth = 0.05f;
        public float CaptureRingWidth = 0.12f;

        [Tooltip("Tools with a longer range than this show it as a line, u.")]
        public float LongRange = 10f;

        [Header("Camera")]
        [Tooltip("The view slides at most this far towards the aim, u.")]
        public float MaxLookAhead = 4f;
        [Tooltip("Shown past the end of the range, so a whole creature fits, u.")]
        public float ReachMargin = 0.7f;
        [Tooltip("The view leans this way at the airlock: full up to the first distance, gone at the second, u.")]
        public Vector2 StationLean = new(-2f, 0f);
        public float StationLeanFull = 5f;
        public float StationLeanEnd = 13f;
        [Tooltip("The middle of the screen stays this far inside Cinder and east of this line in the belt, u.")]
        public float CinderInset = 3f;
        public float BeltWestLimit = -2f;

        [Header("Shake")]
        [Tooltip("Screen pixels of the recoil table per u.")]
        [Min(1f)] public float PixelsPerUnit = 108f;
    }
}
