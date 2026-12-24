namespace Novent.Gameplay.Shared.Equipment
{
    /// <summary>Host only.</summary>
    public interface IEquipmentAuthority : IEquipment
    {
        /// <summary>Adds a tool at level 1 and puts it in the first free slot of players who have one.</summary>
        void Grant(string toolId);
    }
}
