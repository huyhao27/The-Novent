using System;

namespace Novent.UI.Story
{
    /// <summary>What the crew did in this world, for the end-of-chapter screen.</summary>
    public readonly struct ChapterStats
    {
        public ChapterStats(int days, int trips, int trades, int portRank)
        {
            Days = Math.Max(1, days);
            Trips = trips;
            Trades = trades;
            PortRank = portRank;
        }

        public int Days { get; }

        public int Trips { get; }

        public int Trades { get; }

        public int PortRank { get; }
    }
}
