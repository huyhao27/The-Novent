using UnityEngine;

namespace Novent.Gameplay.Shared.Trade
{
    public static class TradeCardReadings
    {
        public static string DockTextKey(ITradeDock dock)
        {
            if (dock.IsClosed)
            {
                return "tradeviews.dock.unrepaired";
            }
            return dock.NeedsReset ? "tradeviews.dock.stuck" : null;
        }

        public static float? OrderPatience(ITradeOrder order)
        {
            return order != null && order.PatienceMax > 0f
                ? Mathf.Clamp01(order.DisplayPatience / order.PatienceMax) : null;
        }

        // A service before delivery shares the order bar, even after it has been accepted.
        public static float? ServicePatience(ITradeShip ship)
        {
            var service = ship?.Service;
            return ship?.State == ShipState.Served && service is { Timing: ServiceTiming.AfterDelivery, PatienceMax: > 0f }
                && service.State is ServiceState.Offered or ServiceState.Accepted
                ? Mathf.Clamp01(service.DisplayPatience / service.PatienceMax) : null;
        }
    }
}
