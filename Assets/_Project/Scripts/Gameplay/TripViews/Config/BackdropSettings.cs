using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Sky, the parallax layers under the play plane and drifting dust. How dark, hazy and dusty it is comes
    /// from SpaceMood.csv; heights, speeds and coverage of the layers from the map file.
    /// </summary>
    [Serializable]
    public sealed class BackdropSettings
    {
        [Tooltip("How far behind the play plane the sky and the nearest layer are pushed along the view, u; the sky stays behind every layer.")]
        public float SkyPushBack = 90f;
        public float LayerPushBack = 30f;
        [Tooltip("Each further layer lies this much deeper, u: enough room for the haze between them.")]
        public float LayerSpacing = 20f;
        [Range(0f, 1f)] public float SkyParallax = 0.05f;
        [Range(0f, 1f)] public float NebulaParallax = 0.03f;
        [Tooltip("Length of the belt over which a layer without coverage in the map file fills up, u.")]
        [Min(1f)] public float SkyTravel = 480f;
        [Tooltip("L2, L3 and L4 of the map file, nearest first.")]
        public DepthLayer[] Layers =
        {
            new DepthLayer
            {
                ArtId = "L2/Near", Variants = 5, CellSize = 9f, NearDensity = 0.3f, FarDensity = 0.55f,
                MinScale = 0.6f, MaxScale = 1.3f, Tint = Color.white
            },
            new DepthLayer
            {
                ArtId = "L2/Mid", Variants = 5, CellSize = 13f, NearDensity = 0.35f, FarDensity = 0.6f,
                MinScale = 0.6f, MaxScale = 1.2f, Tint = new Color(0.78f, 0.8f, 0.9f)
            },
            new DepthLayer
            {
                ArtId = "L2/Far", Variants = 6, CellSize = 12f, NearDensity = 0.35f, FarDensity = 0.55f,
                MinScale = 0.7f, MaxScale = 1.4f, Tint = new Color(0.6f, 0.62f, 0.75f)
            }
        };

        [Tooltip("Average picture of each layer at scale 1, u; turns the coverage of the map file into a number of pieces.")]
        public Vector2[] LayerArtSize = { new Vector2(3.2f, 2f), new Vector2(6.4f, 2f), new Vector2(3.8f, 3f) };
        [Tooltip("The pictures were painted this much darker than the brightness cap of their layer allows.")]
        public float[] LayerArtGain = { 2.13f, 2.9f, 3.8f };
        [Tooltip("Brightness of the layers around Ember and in the depth columns of the map.")]
        public float MooringBrightness = 0.6f;
        public float[] AreaBrightness = { 0.6f, 0.35f, 1f };
        [Tooltip("The mooring area reaches this far from the airlock, u.")]
        [Min(0f)] public float MooringRadius = 22f;
        [Tooltip("The colours of two neighbouring zones blend over this distance, u.")]
        [Min(0.1f)] public float ZoneBorder = 40f;

        [Header("Loose wreckage")]
        [Tooltip("Pictures drifting over the nearest layer; the furthest third of the belt has the second list too.")]
        public string[] Debris =
        {
            "DEBRIS_StripedHull", "DEBRIS_Beam", "DEBRIS_Pipe", "DEBRIS_Hatch", "DEBRIS_Window", "DEBRIS_SolarPanel",
            "DEBRIS_Rib", "DEBRIS_Cable", "DEBRIS_Fan", "DEBRIS_Crate", "DEBRIS_Railing", "DEBRIS_FloorPlate"
        };
        public string[] FarDebris = { "DEBRIS_Rock_1", "DEBRIS_Rock_2", "DEBRIS_Ice_1", "DEBRIS_Ice_2" };
        [Tooltip("Shadows fall on this share of a piece's width around its middle.")]
        [Range(0f, 1f)] public float DebrisReach = 0.45f;

        [Header("Dust")]
        [Tooltip("Front dust never hides an attack: it stays below this share.")]
        [Range(0f, 1f)] public float MaxFrontDust = 0.08f;
        [Tooltip("Front dust leaves this circle around the player clear, u.")]
        [Min(0f)] public float FrontDustHole = 1.5f;
        [Tooltip("One drifting speck per cell at most, u.")]
        [Min(1f)] public float SpeckSpacing = 3.5f;
        [Min(0f)] public float DustMinSize = 0.022f;
        [Min(0f)] public float DustMaxSize = 0.044f;
        [Range(0f, 1f)] public float DustAlpha = 0.28f;
        [Min(0f)] public float DustDrift = 1.5f;
        [Tooltip("A flying player pushes specks aside within this distance, u.")]
        [Min(0f)] public float SpeckPushRadius = 1.8f;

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
        [Tooltip("Half the distance over which it fades, u.")]
        [Min(0.01f)] public float SilhouetteFade = 1f;
        [Tooltip("Shadows of animals wander sideways this far, u, and this fast, radians a second.")]
        public float SilhouetteSway = 1.2f;
        public float SilhouetteSwayRate = 0.35f;
    }
}
