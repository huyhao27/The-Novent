using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>
    /// The trading hour at the port. Open one by sending OpenTradeRequest; TradeStartedEvent and
    /// TradeEndedEvent mark its start and end. Get it with Services.Get&lt;ITrade&gt;().
    /// </summary>
    public interface ITrade
    {
        /// <summary>Whether a session can be opened now, menu aside.</summary>
        Verdict CheckOpen();

        /// <summary>Stage the next session will have.</summary>
        TradeStage NextStage { get; }

        /// <summary>Longest the next session lasts, s.</summary>
        float NextDuration { get; }

        /// <summary>Hull patches the temporary port's menu starts with: what the next task can spare (G85).</summary>
        int SuggestedPortions { get; }

        /// <summary>The oxygen bottle the trader sells after a broken port's session (G86).</summary>
        Verdict CheckTraderOxygen(out int price);

        /// <summary>Products storage can fill at least one portion of, after the other lines of the menu.</summary>
        IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null);

        /// <summary>What opening with this menu takes from storage, or why it cannot.</summary>
        MenuPlan PlanMenu(IReadOnlyList<MenuLine> lines);

        int Reputation { get; }

        /// <summary>1–5 from current reputation.</summary>
        int Rank { get; }

        int HighestRank { get; }

        int SessionsPlayed { get; }

        /// <summary>Why the last session ended without a report (quit mid-session); empty otherwise.</summary>
        TextRef Notice { get; }

        IPortLayout Layout { get; }

        /// <summary>Null when the port is closed.</summary>
        ITradeSession Session { get; }

        /// <summary>The last closed session, null before the first.</summary>
        TradeReport LastReport { get; }
    }
}
