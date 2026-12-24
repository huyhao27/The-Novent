using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Velocity over one step.</summary>
    public readonly struct MotionStep
    {
        public MotionStep(Vector2 end, Vector2 average)
        {
            End = end;
            Average = average;
        }

        public Vector2 End { get; }

        /// <summary>What to move by: keeps distances exact in the step where a speed limit or a stop is reached.</summary>
        public Vector2 Average { get; }
    }
}
