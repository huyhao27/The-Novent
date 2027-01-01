using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>
    /// The open session, read only; it changes only through the Trade requests. Product keys are
    /// TradeProduct ids, plus ":stars" for specimen products.
    /// </summary>
    public interface ITradeSession
    {
        TradeStage Stage { get; }

        /// <summary>Seconds since opening.</summary>
        float Time { get; }

        float DisplayTime => Time;

        float Duration { get; }

        /// <summary>No more ships will arrive.</summary>
        bool IsArrivalClosed { get; }

        IReadOnlyList<ITradeMenuItem> Menu { get; }

        IReadOnlyList<ITradeDock> Docks { get; }

        /// <summary>Ships waiting outside, longest first.</summary>
        IReadOnlyList<ITradeShip> Queue { get; }

        /// <summary>Open orders, oldest first.</summary>
        IReadOnlyList<ITradeOrder> Orders { get; }

        /// <summary>Product in each counter slot, null when empty.</summary>
        IReadOnlyList<string> Counter { get; }

        IReadOnlyDictionary<string, int> Stash { get; }

        /// <summary>Portions of material still in the fabricator, by product.</summary>
        IReadOnlyDictionary<string, int> Loaded { get; }

        /// <summary>Product being made, null when idle.</summary>
        string JobProductKey { get; }

        /// <summary>0–1.</summary>
        float JobProgress { get; }

        float DisplayJobProgress => JobProgress;

        /// <summary>Counter slot kept for the job, -1 when idle.</summary>
        int JobSlot { get; }

        TradeBlock Block { get; }

        float Heat { get; }

        float DisplayHeat => Heat;

        float MaxHeat { get; }

        /// <summary>From this heat the fabricator slows down.</summary>
        float HeatWarning { get; }

        bool IsOverheated { get; }

        float Waste { get; }

        float WasteCapacity { get; }

        /// <summary>False in the tutorial: no heat, no waste.</summary>
        bool HasMaintenance { get; }

        /// <summary>The product a player carries, or null.</summary>
        string Hand(PlayerId player);

        bool IsWorkingAt(TradeWork work, int dock = 0) => false;

        ITradeStats Stats { get; }
    }
}
