using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    public sealed class Leak : ITradeLeak
    {
        public Leak(Vector2 stand, Vector2 mark)
        {
            Stand = stand;
            Mark = mark;
        }

        public Vector2 Stand { get; }

        public Vector2 Mark { get; }

        public bool IsSealed { get; set; }
    }
}
