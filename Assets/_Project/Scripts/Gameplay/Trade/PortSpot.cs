using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>A place in the port where something can be done.</summary>
    public readonly struct PortSpot
    {
        /// <summary>Not a leak.</summary>
        public const int NoLeak = -1;

        /// <param name="leak">Which leak of the hull at that dock.</param>
        public PortSpot(PortSpotKind kind, int index, Vector2 position, int leak = NoLeak)
        {
            Kind = kind;
            Index = index;
            Position = position;
            Leak = leak;
        }

        public PortSpotKind Kind { get; }

        public int Index { get; }

        public Vector2 Position { get; }

        public int Leak { get; }
    }
}
