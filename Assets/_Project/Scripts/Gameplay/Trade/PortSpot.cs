using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>A place in the port where something can be done.</summary>
    public readonly struct PortSpot
    {
        public PortSpot(PortSpotKind kind, int index, Vector2 position)
        {
            Kind = kind;
            Index = index;
            Position = position;
        }

        public PortSpotKind Kind { get; }

        public int Index { get; }

        public Vector2 Position { get; }
    }
}
