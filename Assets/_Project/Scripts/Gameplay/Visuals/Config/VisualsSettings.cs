using System;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Look numbers of the placeholder views; defaults are the demo's.</summary>
    [Serializable]
    public sealed class VisualsSettings
    {
        [Tooltip("Brightness of side faces turned west (screen left), 0-1 of the top face.")]
        public float WestShade = 0.82f;

        [Tooltip("Brightness of side faces turned south (screen right), 0-1 of the top face.")]
        public float SouthShade = 0.56f;

        [Tooltip("Side length in u of one merged chunk of solids.")]
        public float ChunkSize = 32f;

        [Tooltip("Segments of a round solid.")]
        public int CircleSegments = 24;

        [Tooltip("Gray-box size in u for an id without art.")]
        public Vector3 FallbackSize = new Vector3(0.6f, 0.6f, 0.6f);

        public Color32 FallbackColor = new Color32(154, 150, 170, 255);

        public KindColor[] KindColors =
        {
            new KindColor("Wreck", 138, 138, 154),
            new KindColor("Asteroid", 150, 135, 122),
            new KindColor("Hull", 74, 90, 106),
            new KindColor("Shatterline", 90, 74, 58),
            new KindColor("CinderWall", 160, 168, 186),
            new KindColor("CinderDoor", 180, 120, 255),
            new KindColor("CinderProp", 200, 135, 60)
        };

        public CharacterSettings Characters = new();

        public Color32 ColorOfKind(string kind)
        {
            for (var i = 0; i < KindColors.Length; i++)
            {
                if (KindColors[i].Kind == kind)
                {
                    return KindColors[i].Color;
                }
            }
            return FallbackColor;
        }
    }
}
