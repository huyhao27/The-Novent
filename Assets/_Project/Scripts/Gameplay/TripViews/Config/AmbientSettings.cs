using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Small signs of life around the crew that carry no information the rules need.</summary>
    [Serializable]
    public sealed class AmbientSettings
    {
        [Header("Dust in the current round the belt")]
        public Color Streak = new Color32(110, 120, 180, 255);
        [Range(0f, 1f)] public float StreakAlpha = 0.4f;
        [Tooltip("Share of the streaks shown at the shore and at the line where the current grips.")]
        public Vector2 StreakCalmShare = new Vector2(0.15f, 0.7f);
        [Tooltip("While the current carries the player its streaks are this much wider.")]
        public float SweptWidth = 1.8f;

        [Header("Idle suit")]
        public Color Puff = new Color32(174, 182, 220, 255);
        [Min(1f)] public float PuffPeriod = 3f;
        [Min(0.01f)] public float PuffSeconds = 0.4f;
        public float PuffHeight = 0.55f;
        [Range(0f, 1f)] public float PuffAlpha = 0.5f;

        [Header("Lamps")]
        public Color WarmGlow = new Color32(217, 138, 43, 255);
        public float LampGlowRadius = 1.8f;
        public float LampGlowLift = 0.3f;
        [Range(0f, 1f)] public float GlowAlpha = 0.42f;
        [Tooltip("Cinder's broken wall lamps: place on the map and height (y), u.")]
        public Vector3[] DeadLamps =
        {
            new Vector3(93.4f, 2.4f, 71.6f), new Vector3(104.8f, 2.4f, 66.4f), new Vector3(105.4f, 1.6f, 62.6f)
        };

        [Header("Buoys")]
        public Color BuoyLight = new Color32(255, 206, 140, 255);
        public float BuoyLightHeight = 0.6f;
        public float BuoyLightRadius = 2.8f;
        public float BuoyLightStrength = 0.42f;
        [Tooltip("The buoy never gets darker than this between two pulses.")]
        [Range(0f, 1f)] public float BuoyLowest = 0.45f;
        public Color BuoyGlow = new Color32(255, 217, 160, 255);
        public float BuoyGlowRadius = 1.3f;
        public float BuoyGlowHeight = 0.5f;

        [Header("Mouths of side rooms")]
        [Min(0.1f)] public float MouthPeriod = 1.8f;
        public float MouthOnSeconds = 1.2f;
        public float MouthInset = 0.6f;
        public float MouthGlowRadius = 1f;
        public float MouthGlowHeight = 0.4f;
        public Color MouthPlain = new Color32(255, 242, 196, 255);
        public Color MouthOxygen = new Color32(90, 230, 140, 255);
        public Color MouthEel = new Color32(111, 168, 255, 255);
        public Color MouthPassage = Color.white;

        [Header("Inside The Keel")]
        [Tooltip("The roof opens for a player this close to the hollow, u.")]
        public float RoofMargin = 1.5f;
        [Min(0.01f)] public float RoofSeconds = 0.25f;

        [Header("Deep swimmers")]
        [Min(1f)] public float SchoolCell = 22f;
        public string[] SchoolSpecies = { "DL-G01", "DL-G04", "DL-G02" };
        public Vector2 SchoolSpeed = new Vector2(0.5f, 0.9f);
        [Tooltip("Height and animal width on the first and on the second background layer, u.")]
        public Vector2 SchoolHeights = new Vector2(-1.5f, -3f);
        public Vector2 SchoolWidths = new Vector2(0.6f, 0.45f);
        [Tooltip("Width of the animal pictures at scale 1, u.")]
        [Min(0.1f)] public float SchoolArtWidth = 1.4f;

        [Header("Shadow of the player on the wreckage below")]
        public float ShadowWidth = 0.8f;
        [Tooltip("How far the line points down where there is nothing below, u on screen.")]
        public float AbyssLine = 0.65f;
        [Range(0f, 1f)] public float DropLineAlpha = 0.7f;
        public float DropLineWidth = 0.02f;
        public Vector2 DropLineDash = new Vector2(0.037f, 0.056f);
    }
}
