using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;

namespace Novent.Gameplay.StationViews
{
    public readonly struct StationFurniture
    {
        public StationFurniture(MapSolid solid, FurnitureShow show)
        {
            Solid = solid;
            Show = show;
            Caster = solid.IsCircle
                ? ShadowCaster.Round(solid.Center, solid.Radius, solid.Height)
                : ShadowCaster.Standing(SpaceOutline.BoxOf(solid.Center, solid.Size, 0f, solid.RotationDegrees), solid.Height);
        }

        public MapSolid Solid { get; }

        public FurnitureShow Show { get; }

        public ShadowCaster Caster { get; }

        public bool IsShown(bool isWorking)
        {
            return Show == FurnitureShow.Always || (Show == FurnitureShow.WhenWorking) == isWorking;
        }
    }
}
