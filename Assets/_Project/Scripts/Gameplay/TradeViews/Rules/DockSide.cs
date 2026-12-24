using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Which side of the room a dock opens to, read from where its spot is.</summary>
    public readonly struct DockSide
    {
        private DockSide(Vector2 outward, string art)
        {
            Outward = outward;
            FrameState = art;
            FrontState = art + "_Front";
        }

        /// <summary>Unit direction out of the room, along an axis.</summary>
        public Vector2 Outward { get; }

        /// <summary>The dock lies between the camera and the room, so things over its ship would cover the floor.</summary>
        public bool IsNear => Outward.x + Outward.y < 0f;

        /// <summary>Catalog states of the dock frame: the part behind the ship and the part before it.</summary>
        public string FrameState { get; }

        public string FrontState { get; }

        /// <summary>Ships lie along the wall, so on the x sides they are turned.</summary>
        public bool IsShipTurned => Outward.x != 0f;

        public static DockSide Of(IPortLayout layout, int dock)
        {
            var floor = layout.Floor;
            var spot = layout.Dock(dock);
            var north = floor.yMax - spot.y;
            var east = floor.xMax - spot.x;
            var south = spot.y - floor.yMin;
            var west = spot.x - floor.xMin;
            var nearest = Mathf.Min(Mathf.Min(north, east), Mathf.Min(south, west));
            if (nearest == north)
            {
                return new DockSide(Vector2.up, "North");
            }
            if (nearest == east)
            {
                return new DockSide(Vector2.right, "East");
            }
            // No art was drawn for a west dock; the south frame is the other near side.
            return nearest == south ? new DockSide(Vector2.down, "South") : new DockSide(Vector2.left, "South");
        }
    }
}
