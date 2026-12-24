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
        public float BeamWidth = 0.07f;
        public float TracerSeconds = 0.12f;
        public float TracerWidth = 0.06f;
        [Tooltip("Length of a shot's streak when it hits nothing, u.")]
        public float TracerLength = 3.2f;
        [Tooltip("The hand the tool sits in, u above the play plane.")]
        public float HandHeight = 0.74f;
        [Tooltip("Length of a held tool from the hand to its tip, u.")]
        public float ToolLength = 0.36f;
        public float TargetRingPadding = 0.2f;
        public float TargetRingWidth = 0.05f;
        public float CaptureRingWidth = 0.12f;

        [Tooltip("Tools with a longer range than this slide the view towards the aim, u.")]
        public float LongRange = 10f;
        public float MaxLookAhead = 2f;

        [Header("Shake")]
        [Tooltip("Screen pixels of the recoil table per u.")]
        [Min(1f)] public float PixelsPerUnit = 108f;
        public float HitShake = 0.05f;
        public float HitShakeSeconds = 0.2f;
        public float BossPhaseShake = 0.083f;
        public float BossPhaseShakeSeconds = 0.5f;
    }
}
