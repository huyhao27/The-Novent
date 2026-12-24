namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Interaction kinds of the port. TargetId is the counter slot or dock index where one applies.</summary>
    public static class TradeInteractionKinds
    {
        public const string Take = "trade-take";
        public const string Put = "trade-put";
        public const string Stash = "trade-stash";
        public const string Deliver = "trade-deliver";
        public const string Accept = "trade-accept";
        public const string Dispose = "trade-dispose";
        public const string Cool = "trade-cool";
        public const string Reset = "trade-reset";
        public const string Service = "trade-service";
    }
}
