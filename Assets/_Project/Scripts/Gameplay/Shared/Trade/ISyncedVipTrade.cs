namespace Novent.Gameplay.Shared.Trade
{
    public interface ISyncedVipTrade
    {
        VipTradeSnapshot CaptureVipState();
        void ApplyVipState(VipTradeSnapshot? snapshot);
    }
}
