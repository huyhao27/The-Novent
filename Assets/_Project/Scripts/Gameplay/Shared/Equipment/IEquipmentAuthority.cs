using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Equipment
{
    /// <summary>Host only.</summary>
    public interface IEquipmentAuthority : IEquipment
    {
        /// <summary>Adds a tool at level 1 and puts it in the first free slot of players who have one.</summary>
        void Grant(string toolId);

        /// <summary>
        /// Departure: takes the player's chosen bottles out of storage. Until UnpackBottles, BottlesOf
        /// is the number packed.
        /// </summary>
        void PackBottles(PlayerId player);

        /// <summary>The trip is over: puts the bottles left back into storage.</summary>
        void UnpackBottles(PlayerId player, int left);
    }
}
