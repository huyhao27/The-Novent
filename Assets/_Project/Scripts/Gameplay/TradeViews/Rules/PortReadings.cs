using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Turns the session's numbers into what the port's signs say. Text keys are ready-made, so asking is free.</summary>
    public static class PortReadings
    {
        private const char StarSeparator = ':';

        private static readonly TextRef[] s_fabricator =
        {
            new("tradeviews.fabricator.idle"), new("tradeviews.fabricator.working"), new("tradeviews.fabricator.hot"),
            new("tradeviews.fabricator.overheated"), new("tradeviews.fabricator.waste-full"),
            new("tradeviews.fabricator.counter-full")
        };

        // By ServiceKind. A leak cannot be missed.
        private static readonly string[] s_offered =
        {
            "tradeviews.service.offered.recharge", "tradeviews.service.offered.hull", "tradeviews.service.offered.diagnosis"
        };

        private static readonly string[] s_accepted =
        {
            "tradeviews.service.accepted.recharge", "tradeviews.service.accepted.hull", "tradeviews.service.accepted.diagnosis"
        };

        private static readonly string[] s_missed =
        {
            "tradeviews.service.missed.recharge", "tradeviews.service.accepted.hull", "tradeviews.service.missed.diagnosis"
        };

        public static FabricatorState Fabricator(ITradeSession session)
        {
            // The heat takes longest to clear, the counter is emptied in passing.
            if (session.IsOverheated)
            {
                return FabricatorState.Overheated;
            }
            if ((session.Block & TradeBlock.WasteFull) != 0)
            {
                return FabricatorState.WasteFull;
            }
            if ((session.Block & TradeBlock.CounterFull) != 0)
            {
                return FabricatorState.CounterFull;
            }
            if (session.HasMaintenance && session.Heat >= session.HeatWarning)
            {
                return FabricatorState.Hot;
            }
            return session.JobProductKey != null ? FabricatorState.Working : FabricatorState.Idle;
        }

        public static bool IsStopped(FabricatorState state)
        {
            return state >= FabricatorState.Overheated;
        }

        public static TextRef TextOf(FabricatorState state)
        {
            return s_fabricator[(int)state];
        }

        public static string DockTextKey(ITradeDock dock)
        {
            if (dock.NeedsReset)
            {
                return "tradeviews.dock.stuck";
            }
            if (dock.Ship == null)
            {
                return "tradeviews.dock.empty";
            }
            switch (dock.Ship.State)
            {
                case ShipState.Docking:
                    return "tradeviews.dock.docking";
                case ShipState.Undocking:
                    return "tradeviews.dock.leaving";
                default:
                    return "tradeviews.dock.taken";
            }
        }

        /// <summary>Of an offered or accepted service.</summary>
        public static string ServiceTextKey(ITradeService service)
        {
            var state = service.State == ServiceState.Offered ? s_offered : service.IsPaused ? s_missed : s_accepted;
            return state[(int)service.Kind];
        }

        public static string ProductIdOf(string productKey)
        {
            var end = productKey.IndexOf(StarSeparator);
            return end < 0 ? productKey : productKey.Substring(0, end);
        }

        /// <summary>-1 without a quality, 0 = made from a dead specimen, 1–3 stars.</summary>
        public static int StarOf(string productKey)
        {
            var end = productKey.IndexOf(StarSeparator);
            return end < 0 ? -1 : productKey[end + 1] - '0';
        }

        public static TextRef NameOf(string productKey)
        {
            var name = new TextRef("product." + ProductIdOf(productKey));
            var star = StarOf(productKey);
            return star < 0 ? name
                : star == 0 ? new TextRef("trade.product.dead", name)
                : new TextRef("trade.product.stars", name, star);
        }

        /// <summary>The trader's goodbye after the tutorial order, until the ship is gone.</summary>
        public static bool IsSayingGoodbye(ITradeSession session, ITradeShip ship, bool hasInterpreter)
        {
            return hasInterpreter && ship != null && session.Stage == TradeStage.Tutorial && session.Stats.OrdersDelivered > 0
                && (ship.State == ShipState.Served || ship.State == ShipState.Undocking);
        }
    }
}
