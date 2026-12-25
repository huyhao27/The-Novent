using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How the body of one species works while it swims. A rate of 0 leaves that part out.</summary>
    [Serializable]
    public struct SwimStyle
    {
        public string SpeciesId;

        [Tooltip("Wing beats, radians a second; how much the body narrows is WingSquash of FloatProfile.csv.")]
        public float FlapRate;

        [Tooltip("Slow swelling of the body, radians a second and share of its height.")]
        public float SwellRate;
        public float Swell;

        [Tooltip("Strokes a second of an animal that moves in jerks, the share of a stroke that pulls, and what it does to the body.")]
        public float StrokeRate;
        [Range(0.01f, 1f)] public float StrokeShare;
        public float StrokeTilt;
        public float StrokeSquash;
    }
}
