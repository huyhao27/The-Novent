using UnityEngine;

namespace Novent.UI.Hints
{
    /// <summary>
    /// Everything the hints decide on, read from the game once per look. Counts are since the start
    /// of the trip.
    /// </summary>
    public sealed class HintFacts
    {
        public HintPlace Place;
        public bool IsInBelt;
        public int TripIndex;
        public float TripSeconds;
        public Vector2 Position;
        public float OxygenRatio = 1f;

        public bool HasDrill;
        public bool IsHoldingDrill;
        public int DrillSlot;
        public bool IsBeamHolding;
        public bool IsBeamSlipping;
        public bool IsRecalling;
        public bool IsPushedByRim;
        public bool IsAttackComing;

        public bool IsMooringFixed;
        public bool CanFixMooring;
        public bool IsShipWaiting;

        public Vector2? FirstRing;
        public Vector2? NearLoose;
        public Vector2? NearNode;
        public Vector2? NearContainer;
        public Vector2? NearCreature;
        public Vector2? NearBeacon;
        public Vector2? NearNook;

        /// <summary>The practice buoy, when close and still wanted.</summary>
        public Vector2? NearBuoy;
        public Vector2? Home;

        public int Picked;
        public int Mined;
        public int Opened;
        public int Caught;
        public int Killed;
        public int Held;
        public int Saved;
        public int Escaped;
        public int Dashed;
        public int Dodged;
        public int Returned;

        public void ClearCounts()
        {
            Picked = Mined = Opened = Caught = Killed = Held = Saved = Escaped = Dashed = Dodged = Returned = 0;
        }

        public bool IsWithin(Vector2? point, float radius)
        {
            return point.HasValue && (point.Value - Position).sqrMagnitude < radius * radius;
        }
    }
}
