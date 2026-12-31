using UnityEngine;

namespace Novent.Gameplay.Shared.Creatures
{
    public readonly struct BossImpact
    {
        public BossImpact(int sequence, Vector2 point, Vector2 direction, bool isPillar)
        {
            Sequence = sequence;
            Point = point;
            Direction = direction;
            IsPillar = isPillar;
        }

        public int Sequence { get; }
        public Vector2 Point { get; }
        public Vector2 Direction { get; }
        public bool IsPillar { get; }
    }
}
