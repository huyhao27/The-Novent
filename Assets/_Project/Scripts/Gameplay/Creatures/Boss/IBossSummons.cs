using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Driftlife the boss calls into its room.</summary>
    public interface IBossSummons
    {
        int AliveCount { get; }

        void Summon(string speciesId, int count, Vector2 position, Rect room);

        void Clear();
    }
}
