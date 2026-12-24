using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A cache gave its Oxy to a player. Published on every machine.</summary>
    public readonly struct CacheUsedEvent
    {
        public CacheUsedEvent(PlayerId player, string cacheId, float amount)
        {
            Player = player;
            CacheId = cacheId;
            Amount = amount;
        }

        public PlayerId Player { get; }

        public string CacheId { get; }

        public float Amount { get; }
    }
}
