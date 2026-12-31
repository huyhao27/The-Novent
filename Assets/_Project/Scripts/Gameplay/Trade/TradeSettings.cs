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

        /// <summary>Longest the tutorial or a temporary session lasts, s (G51, G82): web 164 SO_TAM.tempDuration.</summary>
        public float TemporaryDuration = 180f;

        /// <summary>Every n-th ship, starting with the first, is the tutorial trader (placeholder mix).</summary>
        public int TraderEvery = 4;

        public string RegularShipType = "TA02";

        /// <summary>Seconds nothing can be done at a ship after a mistake in its service.</summary>
        public float MistakePause = 0.5f;

        /// <summary>Recharge: share of the whole charge per second.</summary>
        public float ChargePerSecond = 0.4f;

        /// <summary>The middle of the bright zone lies between these two charges.</summary>
        public Vector2 ChargeZoneMiddle = new(0.6f, 0.85f);

        public float ChargeZoneWidth = 0.18f;

        public int MinLeaks = 2;
        public int MaxLeaks = 4;

        /// <summary>Seconds of holding at one leak.</summary>
        public float SealSeconds = 1.2f;

        /// <summary>Places a leak can be at, u along the edge from the middle of the dock.</summary>
        public float[] LeakOffsets = { -1.5f, -0.5f, 0.5f, 1.5f };

        /// <summary>How far beyond the edge of the floor a leak is reached from, and is seen at, u.</summary>
        public float LeakStandBeyond = 0.15f;
        public float LeakMarkBeyond = 1f;

        /// <summary>Modules on the diagnosis board; there are keys and buttons for six.</summary>
        [Range(2, 6)] public int Modules = 6;

        /// <summary>Extra hold length so the rules finish a kept-progress hold before the ring does.</summary>
        public float HoldMargin = 0.2f;
    }
}
