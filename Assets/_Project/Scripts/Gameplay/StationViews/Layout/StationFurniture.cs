using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.StationViews
{
    public readonly struct StationFurniture
    {
        public StationFurniture(MapSolid solid, FurnitureShow show)
        {
            Solid = solid;
            Show = show;
        }

        public MapSolid Solid { get; }

        public FurnitureShow Show { get; }

        public bool IsShown(bool isWorking)
        {
            return Show == FurnitureShow.Always || (Show == FurnitureShow.WhenWorking) == isWorking;
        }
    }
}
