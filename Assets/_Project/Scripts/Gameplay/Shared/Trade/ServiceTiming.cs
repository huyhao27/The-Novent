namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Before the delivery it shares the order's patience; after it has its own clock.</summary>
    public enum ServiceTiming
    {
        BeforeDelivery = 0,
        AfterDelivery = 1
    }
}
