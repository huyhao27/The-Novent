using System;

namespace Novent.Gameplay.Shared.Worlds
{
    /// <summary>One saved world as the menu lists it. Plain fields: it is also the index entry on disk.</summary>
    [Serializable]
    public sealed class WorldInfo
    {
        /// <summary>Name the player typed, shown in menus.</summary>
        public string Name;

        /// <summary>Save slot holding the world; derived from the name, stable once created.</summary>
        public string Slot;

        /// <summary>Feeds HostOptions.WorldSeed so a reopened world regenerates the same map and loot.</summary>
        public int Seed;

        /// <summary>UTC ticks of the last save, for sorting the list.</summary>
        public long LastSavedUtcTicks;
    }
}
