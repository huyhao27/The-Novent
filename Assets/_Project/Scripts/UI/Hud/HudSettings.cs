using System;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>When HUD parts appear and warn. How it feels, not balance.</summary>
    [Serializable]
    public sealed class HudSettings
    {
        [Header("Oxy")]
        [Range(0f, 1f)] public float OxygenHalfRatio = 0.5f;
        [Range(0f, 1f)] public float OxygenLowRatio = 0.25f;
        [Range(0f, 1f)] public float OxygenCriticalRatio = 0.1f;

        [Tooltip("Drain above the calmest drain of this trip, times this, counts as fast.")]
        public float FastDrainFactor = 1.05f;

        [Tooltip("Blinks per second of the low-Oxy frame. Steady with reduced motion.")]
        public float WarningBlinkRate = 1f;

        [Header("Cargo")]
        [Range(0f, 1f)] public float CargoNearlyFullRatio = 0.9f;

        [Header("Seconds")]
        public float CargoShownSeconds = 3f;
        public float PickupSeconds = 3f;
        public float ToolNameSeconds = 2f;
        public float ZoneNameSeconds = 2f;
        public float ObjectiveSeconds = 6f;
        public float BeltIdleSeconds = 4f;
        public float ToastSeconds = 3f;
        public float DayCardSeconds = 2.5f;
        public float TallyGainSeconds = 1.5f;

        [Tooltip("A port session shows its last seconds in the danger colour.")]
        public float TradeLastSeconds = 10f;

        [Header("Layout")]
        [Range(0f, 1f)] public float BeltIdleAlpha = 0.6f;
        [Min(1)] public int MaxToasts = 3;
        [Min(1)] public int MaxMenuRows = 5;

        [Tooltip("Pixels an edge arrow keeps from the screen border.")]
        public float EdgeMargin = 96f;

        [Tooltip("Pixels between two edge arrows that point the same way.")]
        public float EdgeArrowGap = 92f;

        [Tooltip("u above the ground where prompts float.")]
        public float PromptHeight = 2.2f;

        [Header("Refresh")]
        [Tooltip("Seconds between two looks at map marks. Arrows move every frame.")]
        public float MapRefreshSeconds = 0.25f;

        [Tooltip("Seconds between two rebuilds of the port's lists.")]
        public float PortRefreshSeconds = 0.2f;
    }
}
