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

        [Header("Schools behind the belt")]
        [Tooltip("The first kind is the near one: loud things scatter it.")]
        public DeepSwimmer[] DeepSwimmers =
        {
            new DeepSwimmer
            {
                LayerId = "L2", SpeciesId = "DL-G01", Pause = new Vector2(5f, 9f), FirstAfter = 2f, MostSchools = 2,
                Counts = new[] { new Vector2Int(5, 6), new Vector2Int(6, 8), new Vector2Int(7, 9) },
                Speed = 1.3f, Size = 0.9f, Parallax = 0.85f, Color = new Color32(108, 95, 158, 230)
            },
            new DeepSwimmer
            {
                LayerId = "L3", SpeciesId = "DL-G02", Pause = new Vector2(15f, 25f), FirstAfter = 3f, MostSchools = 1,
                Speed = 0.42f, Size = 3f, Parallax = 0.65f, Color = new Color32(85, 74, 130, 230)
            },
            new DeepSwimmer
            {
                LayerId = "", SpeciesId = "DL-G02", Pause = new Vector2(20f, 35f), FirstAfter = 12f, MostSchools = 1,
                Speed = 5f, Size = 2.4f, Parallax = 1.1f, Color = new Color(0f, 0f, 0f, 0.35f)
            }
        };
        [Tooltip("A dash or a shot bursts near schools apart within this distance, u.")]
        public float DeepScatterRange = 3.5f;
        [Tooltip("No new school while an attack is this close to the player, u.")]
        public float DeepQuietRange = 8f;
        [Tooltip("They are gone this close to a real animal and clear 1 u further out.")]
        public float DeepHideRange = 4f;
        [Tooltip("Scrapmaw passes once when the player comes this close to its portal, u.")]
        public float DeepBossRange = 14f;
        [Tooltip("Number in the list above whose layer it uses.")]
        public int DeepBossKind = 1;
        public float DeepBossSize = 5f;
        public float DeepBossSpeed = 0.8f;

        [Header("Shadows on the belt and what lies below it")]
        public float ShadowWidth = 0.8f;
        [Tooltip("Things lying around: width of the shadow, u.")]
        public float ThingShadowWidth = 0.8f;
        [Tooltip("Strength of all shadows but the crew's, on the floor and on anything deeper.")]
        [Range(0f, 1f)] public float ThingShadowOnFloor = 0.29f;
        [Range(0f, 1f)] public float ThingShadowBelow = 0.45f;
        [Tooltip("How far the line points down where there is nothing below, u on screen.")]
        public float AbyssLine = 0.65f;
        [Range(0f, 1f)] public float DropLineAlpha = 0.7f;
        public float DropLineWidth = 0.02f;
        public Vector2 DropLineDash = new Vector2(0.037f, 0.056f);
    }
}
