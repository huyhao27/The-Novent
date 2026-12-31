using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>Only knows whether the port is open.</summary>
    public sealed class FakeTrade : ITrade
    {
        private static readonly ITradeSession s_open = new OpenSession();

        public bool IsOpen { get; set; }

        public ITradeSession Session => IsOpen ? s_open : null;

        public TradeStage NextStage => throw new NotSupportedException();
        public float NextDuration => throw new NotSupportedException();
        public int SuggestedPortions => throw new NotSupportedException();
        public Verdict CheckTraderOxygen(out int price) => throw new NotSupportedException();
        public int Reputation => throw new NotSupportedException();
        public int Rank => throw new NotSupportedException();
        public int HighestRank => throw new NotSupportedException();
        public int SessionsPlayed => throw new NotSupportedException();
        public IPortLayout Layout => throw new NotSupportedException();
        public TradeReport LastReport => throw new NotSupportedException();
        public TextRef Notice => throw new NotSupportedException();

        public Verdict CheckOpen() => throw new NotSupportedException();

        public IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null) => throw new NotSupportedException();

        public MenuPlan PlanMenu(IReadOnlyList<MenuLine> lines) => throw new NotSupportedException();

        private sealed class OpenSession : ITradeSession
        {
            public TradeStage Stage => throw new NotSupportedException();
            public float Time => throw new NotSupportedException();
            public float Duration => throw new NotSupportedException();
            public bool IsArrivalClosed => throw new NotSupportedException();
            public IReadOnlyList<ITradeMenuItem> Menu => throw new NotSupportedException();
            public IReadOnlyList<ITradeDock> Docks => throw new NotSupportedException();
            public IReadOnlyList<ITradeShip> Queue => throw new NotSupportedException();
            public IReadOnlyList<ITradeOrder> Orders => throw new NotSupportedException();
            public IReadOnlyList<string> Counter => throw new NotSupportedException();
            public IReadOnlyDictionary<string, int> Stash => throw new NotSupportedException();
            public IReadOnlyDictionary<string, int> Loaded => throw new NotSupportedException();
            public string JobProductKey => throw new NotSupportedException();
            public float JobProgress => throw new NotSupportedException();
            public int JobSlot => throw new NotSupportedException();
            public TradeBlock Block => throw new NotSupportedException();
            public float Heat => throw new NotSupportedException();
            public float MaxHeat => throw new NotSupportedException();
            public float HeatWarning => throw new NotSupportedException();
            public bool IsOverheated => throw new NotSupportedException();
            public float Waste => throw new NotSupportedException();
            public float WasteCapacity => throw new NotSupportedException();
            public bool HasMaintenance => throw new NotSupportedException();
            public ITradeStats Stats => throw new NotSupportedException();

            public string Hand(PlayerId player) => throw new NotSupportedException();
        }
    }
}
