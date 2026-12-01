using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The world is about to be written: each module puts its current state into SaveService under
    /// its own key now, synchronously. Published on the host.
    /// </summary>
    public readonly struct WorldSavingEvent
    {
        public WorldSavingEvent(WorldInfo world)
        {
            World = world;
        }

        public WorldInfo World { get; }
    }
}
