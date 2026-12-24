using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Oxy dropped past a warning level. Published on that player's machine, once per level.</summary>
    public readonly struct OxygenWarningEvent
    {
        public OxygenWarningEvent(PlayerId player, int level)
        {
            Player = player;
            Level = level;
        }

        public PlayerId Player { get; }

        /// <summary>1 = half, 2 = low, 3 = critical.</summary>
        public int Level { get; }
    }
}
