using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The edge of a room's roof: its floor grown to the outer face of the walls.</summary>
    public static class RoomRim
    {
        public static SpaceOutline Of(SpacePlan plan, StationLayoutSettings settings)
        {
            if (plan.Corners == null || plan.Corners.Length < 3)
            {
                var size = plan.Size + Vector2.one * (settings.RimWidth * 2f);
                return new SpaceOutline(SpaceOutline.BoxOf(plan.Center, size, Mathf.Min(size.x, size.y) * settings.CornerShare,
                    plan.RotationDegrees));
            }
            var middle = Vector2.zero;
            foreach (var corner in plan.Corners)
            {
                middle += corner / plan.Corners.Length;
            }
            return new SpaceOutline(Array.ConvertAll(plan.Corners, p => middle + (p - middle) * settings.RimScale));
        }
    }
}
