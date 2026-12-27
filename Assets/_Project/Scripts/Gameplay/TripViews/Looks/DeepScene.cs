using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the schools need to know about the picture they cross.</summary>
    public struct DeepScene
    {
        public Vector2 Focus;

        /// <summary>u on screen, right and up.</summary>
        public Vector2 HalfView;

        /// <summary>Depth column of the belt, counted from Ember.</summary>
        public int Area;

        /// <summary>The player has enough to look at: no new schools.</summary>
        public bool IsBusy;

        public bool IsCalm;

        /// <summary>Of the animals to show.</summary>
        public float Share;

        public BeltGaps Gaps;
    }
}
