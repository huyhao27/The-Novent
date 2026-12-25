using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.StationViews
{
    /// <summary>One space of the built station: its floor, walls, furniture and openings.</summary>
    public sealed class StationSpace
    {
        public StationSpace(SpacePlan plan, SpaceOutline outline, SpaceOutline rim)
        {
            Plan = plan;
            Outline = outline;
            Rim = rim;
        }

        public string Id => Plan.Id;

        public SpacePlan Plan { get; }

        /// <summary>The floor.</summary>
        public SpaceOutline Outline { get; }

        /// <summary>The edge of the roof, outside the walls. Null for a corridor.</summary>
        public SpaceOutline Rim { get; }

        public List<MapSolid> Walls { get; } = new();

        public List<StationFurniture> Furniture { get; } = new();

        public List<StationOpening> Openings { get; } = new();
    }
}
