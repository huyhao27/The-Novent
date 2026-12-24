using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A gap in a wall where another floor continues.</summary>
    public readonly struct StationOpening
    {
        public StationOpening(Vector2 from, Vector2 to)
        {
            From = from;
            To = to;
        }

        public Vector2 From { get; }

        public Vector2 To { get; }

        public float Width => Vector2.Distance(From, To);
    }
}
