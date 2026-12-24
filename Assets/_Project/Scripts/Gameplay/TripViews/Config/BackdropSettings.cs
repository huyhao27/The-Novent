using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Sky, the parallax layers under the play plane and drifting dust.</summary>
    [Serializable]
    public sealed class BackdropSettings
    {
        public string SkyId = "ENV-01";

        [Tooltip("How far behind the play plane the sky and the layers are pushed along the view, u; the sky stays behind every layer.")]
        public float SkyPushBack = 90f;
        public float LayerPushBack = 30f;

        [Tooltip("Size of the sky picture on screen before scaling, u.")]
        public Vector2 SkySize = new Vector2(14.7f, 9.11f);
        [Range(0f, 1f)] public float SkyParallax = 0.05f;

        [Tooltip("Lengths of the map the sky slides across, u.")]
        [Min(1f)] public float SkyTravel = 480f;

        public DepthLayer[] Layers =
        {
            new DepthLayer
            {
                ArtId = "L2/Near", Variants = 5, CellSize = 9f, NearDensity = 0.3f, FarDensity = 0.55f,
                Parallax = 0.85f, MinHeight = -2.5f, MaxHeight = -1.5f, MinScale = 0.6f, MaxScale = 1.3f,
                Tint = Color.white, Drift = 0.15f
            },
            new DepthLayer
            {
                ArtId = "L2/Mid", Variants = 5, CellSize = 13f, NearDensity = 0.35f, FarDensity = 0.6f,
                Parallax = 0.65f, MinHeight = -5f, MaxHeight = -4f, MinScale = 0.6f, MaxScale = 1.2f,
                Tint = new Color(0.78f, 0.8f, 0.9f), Drift = 0.6f
            },
            new DepthLayer
            {
                ArtId = "L2/Far", Variants = 6, CellSize = 12f, NearDensity = 0.35f, FarDensity = 0.55f,
                Parallax = 0.4f, MinHeight = -12f, MaxHeight = -8f, MinScale = 0.7f, MaxScale = 1.4f,
                Tint = new Color(0.6f, 0.62f, 0.75f), Drift = 1f
            }
        };

        [Header("Dust")]
        [Min(1f)] public float DustCell = 7f;
        [Min(0f)] public float DustMinSize = 0.022f;
        [Min(0f)] public float DustMaxSize = 0.044f;
        [Range(0f, 1f)] public float DustAlpha = 0.28f;
        [Min(0f)] public float DustDrift = 1.5f;

        [Header("Sights")]
        [Tooltip("Parallax of far wrecks and animal shadows.")]
        [Range(0f, 1f)] public float SightParallax = 0.85f;
        public string WreckArtId = "L2/Near";
        [Min(1)] public int WreckArtVariants = 5;
        [Min(0.1f)] public float WreckArtWidth = 3.3f;
        [Tooltip("The map does not say which animal casts a shadow, so all use this one.")]
        public string SilhouetteId = "DL-G02";
        public Color SilhouetteTint = new Color(0.16f, 0.19f, 0.36f);
        [Min(0.1f)] public float SilhouetteArtWidth = 1.4f;
        [Tooltip("The shadow of an animal fades out this close to a real one, u.")]
        [Min(0f)] public float SilhouetteHideRange = 7f;
    }
}
