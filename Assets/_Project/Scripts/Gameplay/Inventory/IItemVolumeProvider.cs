namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Looks up the volume in Khoi occupied by one unit of an item. Implemented by InventoryConfig
    /// now and replaceable by ContentDatabase once the JSON importer lands.
    /// </summary>
    public interface IItemVolumeProvider
    {
        /// <summary>Gets the volume per unit in Khoi; returns false when itemId is not registered.</summary>
        bool TryGetVolume(string itemId, out int volume);
    }
}
