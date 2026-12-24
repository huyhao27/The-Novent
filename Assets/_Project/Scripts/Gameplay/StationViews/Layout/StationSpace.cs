using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.StationViews
{
    /// <summary>One space of the built station: its floor, walls, furniture and openings.</summary>
    public sealed class StationSpace
    {
        public StationSpace(SpacePlan plan, SpaceOutline outline)
        {
            Plan = plan;
            Outline = outline;
        }

        public string Id => Plan.Id;

        public SpacePlan Plan { get; }

        public SpaceOutline Outline { get; }

        public List<MapSolid> Walls { get; } = new();

        public List<StationFurniture> Furniture { get; } = new();

        public List<StationOpening> Openings { get; } = new();
    }
}
