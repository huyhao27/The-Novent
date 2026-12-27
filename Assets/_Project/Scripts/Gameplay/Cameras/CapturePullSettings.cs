using System;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>How the camera closes in on a creature while it is being captured.</summary>
    [Serializable]
    public sealed class CapturePullSettings
    {
        [Tooltip("Share the view closes in by as soon as the beam holds, and the seconds that takes.")]
        [Range(0f, 0.5f)] public float NudgeZoom = 0.02f;
        [Min(0.01f)] public float NudgeSeconds = 0.08f;

        [Tooltip("Share the view has closed in by at the end of a capture.")]
        [Range(0f, 0.5f)] public float MaxZoom = 0.14f;
        [Tooltip("The same while something attacks from the edge of the screen, and the seconds to change over.")]
        [Range(0f, 0.5f)] public float ThreatenedZoom = 0.07f;
        [Min(0.01f)] public float ThreatSeconds = 0.25f;

        [Tooltip("At the end the middle of the screen has moved this share of the way to the creature.")]
        [Range(0f, 1f)] public float CenterShare = 0.35f;

        [Tooltip("From this progress on the picture trembles, up to this far, u.")]
        [Range(0f, 0.99f)] public float TrembleFrom = 0.7f;
        [Min(0f)] public float Tremble = 0.024f;
        [Tooltip("Pull along the beam while it slips, u, and how quickly that comes and goes, seconds.")]
        [Min(0f)] public float SlipShake = 0.072f;
        [Min(0.01f)] public float SlipSeconds = 0.06f;

        [Header("Afterwards")]
        [Tooltip("One last push when the creature is caught.")]
        [Range(0f, 0.5f)] public float CatchZoom = 0.03f;
        [Min(0.01f)] public float CatchSeconds = 0.06f;
        [Min(0.01f)] public float CaughtReturnSeconds = 0.35f;
        [Min(0.01f)] public float ReturnSeconds = 0.3f;

        [Tooltip("Player and creature stay inside this share of the screen, with this margin round them, u.")]
        [Range(0.1f, 1f)] public float SafeFrame = 0.9f;
        [Min(0f)] public float SafeMargin = 1.3f;
        [Tooltip("Share of the zoom left with reduced motion.")]
        [Range(0f, 1f)] public float CalmShare = 0.5f;
    }
}
