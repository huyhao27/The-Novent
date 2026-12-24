using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>What acts on the flyer in one step.</summary>
    public struct FlightControl
    {
        /// <summary>Direction, length 0–1.</summary>
        public Vector2 Steer;
        public bool IsBraking;
        /// <summary>u/s.</summary>
        public float MaxSpeed;
        /// <summary>Vents, u/s.</summary>
        public Vector2 Flow;
        /// <summary>The open rim pushing back in, u/s.</summary>
        public Vector2 Rim;
    }
}
