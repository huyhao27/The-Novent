using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A player tried to give a ship a different product from its order.</summary>
    public readonly struct TradeDeliveryRejectedEvent
    {
        public TradeDeliveryRejectedEvent(PlayerId player, int dock)
        {
            Player = player;
            Dock = dock;
        }

        public PlayerId Player { get; }

        public int Dock { get; }
    }
}
