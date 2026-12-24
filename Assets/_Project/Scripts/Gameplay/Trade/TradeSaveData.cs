using System;

namespace Novent.Gameplay.Trade
{
    [Serializable]
    public sealed class TradeSaveData
    {
        public const string Key = "trade";

        public int reputation;
        public int highestRank = 1;
        public int sessionsPlayed;

        /// <summary>Saved true means the game was left mid-session.</summary>
        public bool isSessionOpen;
    }
}
