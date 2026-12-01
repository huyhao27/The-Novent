using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A world was created or opened; SaveService now holds its sections. Modules restore their state
    /// from their own key here (a new world has none). Published on the host.
    /// </summary>
    public readonly struct WorldOpenedEvent
    {
        public WorldOpenedEvent(WorldInfo world, bool isNew)
        {
            World = world;
            IsNew = isNew;
        }

        public WorldInfo World { get; }

        public bool IsNew { get; }
    }
}
