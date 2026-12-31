using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>The settled result of one session. Item lists use product keys.</summary>
    public sealed class TradeReport
    {
        public int Day;
        public TradeStage Stage;

        /// <summary>A broken port's session: no services, no reputation, the trader sells oxygen.</summary>
        public bool IsTemporary;

        public int OxygenSold;
        public int Goods;
        public int Tips;
        public int ServicePay;
        public int Tally;
        public int OrdersTaken;
        public int OrdersDelivered;
        public int ShipsLeft;
        public int ServicesAccepted;
        public int ServicesDone;
        public IReadOnlyList<ItemAmount> Sold;
        public IReadOnlyList<ItemAmount> Leftover;

        /// <summary>Portions of loaded material that were never made.</summary>
        public IReadOnlyList<ItemAmount> Lost;

        public int ReputationBefore;
        public int ReputationChange;
        public int ReputationAfter;
        public int Rank;
        public int HighestRank;
        public bool HasDisposedWaste;
        public bool HasCooled;

        /// <summary>The stop that cost the most time; empty when nothing stopped for a second.</summary>
        public TextRef Cause;
    }
}
