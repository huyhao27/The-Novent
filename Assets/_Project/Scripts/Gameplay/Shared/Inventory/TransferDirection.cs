namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>Direction of a player-requested transfer between bag and shared storage. Append only.</summary>
    public enum TransferDirection
    {
        BagToStorage = 0,
        StorageToBag = 1
    }
}
