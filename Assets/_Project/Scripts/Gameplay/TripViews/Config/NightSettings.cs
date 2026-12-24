using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Night darkens the background and solids only: things to take and things that hurt stay as bright as by day.</summary>
    [Serializable]
    public sealed class NightSettings
    {
        public Color Color = new Color32(0, 18, 42, 255);
        [Range(0f, 0.9f)] public float Darkness = 0.55f;

        [Tooltip("Fully lit radius around the player, u.")]
        [Min(0f)] public float LightRadius = 2.5f;

        [Tooltip("Where the light has faded into full darkness, u.")]
        [Min(0f)] public float LightReach = 7f;

        [Tooltip("Share of the background pieces that stay visible at night.")]
        [Range(0f, 1f)] public float BackdropKeep = 0.65f;

        [Tooltip("Radius of the glow of living things, times their body radius.")]
        [Min(0f)] public float CreatureGlow = 2.4f;
        public Color CreatureGlowColor = new Color32(120, 190, 255, 70);
    }
}
