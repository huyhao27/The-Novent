using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Creatures
{
    /// <summary>What the animals of one space share to move around in it.</summary>
    public sealed class CreatureNavigation
    {
        public CreatureNavigation(IMapGeometry geometry, NavigationSettings settings)
        {
            Geometry = geometry;
            Settings = settings;
            Water = new OpenWater(geometry);
            Finder = new PathFinder(geometry, Water, settings);
        }

        public IMapGeometry Geometry { get; }

        public NavigationSettings Settings { get; }

        public OpenWater Water { get; }

        public PathFinder Finder { get; }
    }
}
