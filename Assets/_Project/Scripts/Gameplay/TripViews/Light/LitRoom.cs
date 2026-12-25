using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A room that is lit apart from what lies around it.</summary>
    public struct LitRoom
    {
        public Rect Floor;

        /// <summary>Colour times brightness.</summary>
        public Color Ambient;

        /// <summary>0–1.</summary>
        public float CornerDark;

        /// <summary>0–1 while the light of the place comes and goes.</summary>
        public float Weight;
    }
}
