using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Floor and walls, or the prefab that replaces them. Nothing where the room is painted.</summary>
    public static class PortRoomView
    {
        // Ground decals lie at 0.01.
        private const float FloorHeight = 0.005f;

        public static void Build(PortKit kit, IPortLayout layout)
        {
            if (kit.IsPainted)
            {
                return;
            }
            if (kit.Settings.RoomPrefab != null)
            {
                Object.Instantiate(kit.Settings.RoomPrefab, layout.Floor.center.ToWorld(), Quaternion.identity, kit.Root);
                return;
            }
            kit.Factory.CreateSolid(
                MapSolid.Box("port-floor", VisualIds.PortFloor, layout.Floor.center, layout.Floor.size, 0f, FloorHeight), kit.Root);
            kit.Factory.CreateSolids(PortWalls.Build(layout, kit.Settings), kit.Root);
        }
    }
}
