using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Tests.UI.Fakes
{
    /// <summary>The port and one session as plain values.</summary>
    internal sealed class FakePort : ITrade, ITradeSession, ITradeStats, IPortLayout
    {
        public readonly List<FakeDock> DockList = new();
        public readonly List<ITradeShip> Waiting = new();
        public readonly List<ITradeOrder> OrderList = new();
        public readonly List<ITradeMenuItem> MenuList = new();
        public readonly List<string> CounterList = new() { null, null };
        public readonly Dictionary<string, int> Stashed = new();
        public readonly Dictionary<string, int> LoadedStock = new();

        public readonly List<ProductOffer> OfferList = new();

        public Verdict OpenVerdict = Verdict.Ok;
        public Verdict MenuVerdict = Verdict.Ok;
        public ITradeSession Session { get; set; }
        public TradeReport LastReport { get; set; }
        public TradeStage Stage { get; set; } = TradeStage.Stage1;
        public float Time { get; set; }
        public string JobProductKey { get; set; }
        public TradeBlock Block { get; set; }
        public float Heat { get; set; }
        public bool HasMaintenance { get; set; }
        public int OrdersTaken { get; set; }
        public int OrdersDelivered { get; set; }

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
        public IPortLayout Layout => this;
        public float Duration => 180f;
        public bool IsArrivalClosed => false;
        public IReadOnlyList<ITradeMenuItem> Menu => MenuList;
        public IReadOnlyList<ITradeDock> Docks => DockList;
        public IReadOnlyList<ITradeShip> Queue => Waiting;
        public IReadOnlyList<ITradeOrder> Orders => OrderList;
        public IReadOnlyList<string> Counter => CounterList;
        public IReadOnlyDictionary<string, int> Stash => Stashed;
        public IReadOnlyDictionary<string, int> Loaded => LoadedStock;
        public float JobProgress => 0f;
        public int JobSlot => 0;
        public float MaxHeat => 100f;
        public float HeatWarning => 75f;
        public bool IsOverheated => false;
        public float Waste => 0f;
        public float WasteCapacity => 100f;
        public ITradeStats Stats => this;
        public int Goods => 0;
        public int Tips => 0;
        public int ServicePay => 0;
        public int Tally => 0;
        public int ReputationChange => 0;
        public int ShipsLeft => 0;
        public int ServicesAccepted => 0;
        public int ServicesDone => 0;
        public Rect Floor => default;
        public Vector2 Fabricator => default;
        public int CounterSlots => 2;
        Vector2 IPortLayout.Stash => default;
        public Vector2 Cooling => default;
        Vector2 IPortLayout.Waste => default;
        public int DockCount => DockList.Count;
        public float InteractRange => 1.5f;

        public Verdict CheckOpen()
        {
            return OpenVerdict;
        }

        public IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null)
        {
            return OfferList;
        }

        public MenuPlan PlanMenu(IReadOnlyList<MenuLine> lines)
        {
            var none = new List<ItemAmount>();
            return new MenuPlan(MenuVerdict, none, none, new List<string>(), none);
        }

        public string Hand(PlayerId player)
        {
            return null;
        }

        public Vector2 Dock(int index)
        {
            return new Vector2(index * 10f, 0f);
        }

        Vector2 IPortLayout.Counter(int slot)
        {
            return default;
        }
    }
}
