using Novent.Gameplay.Shared.Trade;

namespace Novent.UI.Port
{
    /// <summary>What a trader shows in pictures while nobody on the station can translate (G51b). In the order of the sheet.</summary>
    public enum TraderBubble
    {
        Visit,
        Ask,
        Wait,
        Pay,
        Oxygen,
        Drawing,
        Goodbye
    }

    public static class TraderBubbles
    {
        public const string SheetId = "NPC_Tikko_Bubbles_Sheet";
        public const int Count = 7;

        /// <summary>As bongCua in render/cang-hud.mjs of web 164.</summary>
        /// <param name="drawingSeconds">The last seconds of the first order's stay, in which the drawing is handed over.</param>
        public static TraderBubble Of(TradeStage stage, ITradeShip ship, float drawingSeconds)
        {
            var isTutorial = stage == TradeStage.Tutorial;
            switch (ship.State)
            {
                case ShipState.Docking:
                    return TraderBubble.Visit;
                case ShipState.Waiting:
                    var patience = TradeCardReadings.OrderPatience(ship.Order);
                    return patience.HasValue && PortReader.LevelOf(patience.Value, 1f) == PatienceLevel.Danger
                        ? TraderBubble.Wait
                        : TraderBubble.Ask;
                case ShipState.Served:
                    return isTutorial && ship.TimeLeft <= drawingSeconds ? TraderBubble.Drawing : TraderBubble.Pay;
                default:
                    return ship.IsRepaired && !isTutorial ? TraderBubble.Pay : TraderBubble.Goodbye;
            }
        }
    }
}
