using System;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>
    /// Port room layout and pacing feel. The floor is 13 x 8 u (G54); positions are placeholders until
    /// the graybox is measured. Balance numbers live in the tables.
    /// </summary>
    [Serializable]
    public sealed class TradeSettings
    {
        public Vector2 FloorSize = new(13f, 8f);
        public Vector2 Start = new(-1.6f, 0f);
        public Vector2 StartFacing = new(0.7071068f, -0.7071068f);
        public Vector2 Fabricator = new(-4.6f, 0f);
        public Vector2[] Counter = { new(-3.1f, 1.1f), new(-3.1f, 0f), new(-3.1f, -1.1f) };
        public Vector2 Stash = new(-3.1f, -2.4f);
        public Vector2 Cooling = new(-5.2f, 3.1f);
        public Vector2 Waste = new(-5.3f, -1.7f);
        public Vector2[] Docks = { new(2.6f, 2.6f), new(5f, 0f), new(2.6f, -2.6f) };

        // Slightly smaller than the models (G54b); the counter is one block so nobody snags on the gaps.
        public PortBlock[] Blocks =
        {
            new("fabricator", -4.6f, 0f, 0.5f, 0.5f),
            new("counter", -3.1f, 0f, 0.3f, 1.4f),
            new("stash", -3.1f, -2.4f, 0.4f, 0.3f),
            new("cooling", -5.2f, 3.1f, 0.35f, 0.35f),
            new("waste", -5.3f, -1.7f, 0.35f, 0.35f)
        };

        public float BlockHeight = 1f;

        /// <summary>Seconds after opening at which the tutorial ship arrives.</summary>
        public float TutorialArrival = 2f;

        /// <summary>Every n-th ship, starting with the first, is the tutorial trader (placeholder mix).</summary>
        public int TraderEvery = 4;

        public string RegularShipType = "TA02";

        /// <summary>Extra hold length so the rules finish a kept-progress hold before the ring does.</summary>
        public float HoldMargin = 0.2f;
    }
}
