using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>One dock and the machine.</summary>
    internal sealed class FakePort : ITrade, ITradeSession, ITradeDock, ITradeStats
    {
        public TradeStage Stage { get; set; } = TradeStage.Stage1;

        public ITradeShip Ship { get; set; }

        public string JobProductKey { get; set; }

        public float JobProgress { get; set; }

        public TradeBlock Block { get; set; }

        public float Heat { get; set; }

        public bool IsOverheated { get; set; }

        public int OrdersDelivered { get; set; }

        public ITradeSession Session => this;

        public ITradeStats Stats => this;

        public IReadOnlyList<ITradeDock> Docks => new ITradeDock[] { this };

        public int Index => 0;

        public bool IsClosed => false;

        public bool NeedsReset => false;

        public TradeStage NextStage => Stage;

        public float NextDuration => 300f;

        public int SuggestedPortions => 0;

        public Verdict CheckTraderOxygen(out int price)
        {
            price = 0;
            return Verdict.No("trade.oxygen.none");
        }

        public int Reputation => 0;

        public int Rank => 0;

        public int HighestRank => 0;

        public int SessionsPlayed => 0;

        public TextRef Notice => default;

        public IPortLayout Layout => null;

        public TradeReport LastReport { get; set; }

        public float Time => 0f;

        public float Duration => 100f;

        public bool IsArrivalClosed => false;

        public IReadOnlyList<ITradeMenuItem> Menu => Array.Empty<ITradeMenuItem>();

        public IReadOnlyList<ITradeShip> Queue => Array.Empty<ITradeShip>();

        public IReadOnlyList<ITradeOrder> Orders => Array.Empty<ITradeOrder>();

        public IReadOnlyList<string> Counter => Array.Empty<string>();

        public IReadOnlyDictionary<string, int> Stash => new Dictionary<string, int>();

        public IReadOnlyDictionary<string, int> Loaded => new Dictionary<string, int>();

        public int JobSlot => 0;

        public float MaxHeat => 100f;

        public float HeatWarning => 70f;

        public float Waste => 0f;

        public float WasteCapacity => 10f;

        public bool HasMaintenance => false;

        public int Goods => 0;

        public int Tips => 0;

        public int ServicePay => 0;

        public int Tally => 0;

        public int ReputationChange => 0;

        public int OrdersTaken => 0;

        public int ShipsLeft => 0;

        public int ServicesAccepted => 0;

        public int ServicesDone => 0;

        public string Hand(PlayerId player)
        {
            return null;
        }

        public Verdict CheckOpen()
        {
            return Verdict.Ok;
        }

        public IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null)
        {
            return Array.Empty<ProductOffer>();
        }

        public MenuPlan PlanMenu(IReadOnlyList<MenuLine> lines)
        {
            return default;
        }
    }
}
