using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Equipment
{
    /// <summary>Host only.</summary>
    public interface IEquipmentAuthority : IEquipment
    {
        /// <summary>Adds a tool to the local player at level 1.</summary>
        void Grant(string toolId);

        void Grant(PlayerId player, string toolId);

        void GrantForProfile(string profile, string toolId);

        /// <summary>
        /// Departure: takes the player's chosen bottles out of storage. Until UnpackBottles, BottlesOf
        /// is the number packed.
        /// </summary>
        void PackBottles(PlayerId player);

        /// <summary>The trip is over: puts the bottles left back into storage.</summary>
        void UnpackBottles(PlayerId player, int left);
    }
}
