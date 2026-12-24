using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The port's walls around its floor, open at every dock. Only for show: the floor's edge stops the walker.</summary>
    public static class PortWalls
    {
        private static readonly Vector2[] s_sides = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        public static List<MapSolid> Build(IPortLayout layout, PortViewsSettings settings)
        {
            var walls = new List<MapSolid>();
            foreach (var side in s_sides)
            {
                AddSide(layout, settings, side, walls);
            }
            return walls;
        }

        private static void AddSide(IPortLayout layout, PortViewsSettings settings, Vector2 outward, List<MapSolid> walls)
        {
            var half = layout.Floor.size * 0.5f;
            var center = layout.Floor.center;
            var isAlongX = outward.x == 0f;
            // The sides along x also fill the corners.
            var reach = isAlongX ? half.x + settings.WallThickness : half.y;
            var line = center + outward * ((isAlongX ? half.y : half.x) + settings.WallThickness * 0.5f);
            // The camera looks along +x+z, so walls on those sides stand behind the room.
            var height = outward.x + outward.y > 0f ? settings.FarWallHeight : settings.NearWallHeight;

            var gaps = new List<float>();
            for (var i = 0; i < layout.DockCount; i++)
            {
                if (DockSide.Of(layout, i).Outward == outward)
                {
                    var offset = layout.Dock(i) - center;
                    gaps.Add(isAlongX ? offset.x : offset.y);
                }
            }
            gaps.Sort();

            var start = -reach;
            foreach (var gap in gaps)
            {
                Add(start, gap - settings.DockGap);
                start = gap + settings.DockGap;
            }
            Add(start, reach);

            void Add(float from, float to)
            {
                if (to <= from)
                {
                    return;
                }
                var middle = (from + to) * 0.5f;
                var length = to - from;
                walls.Add(MapSolid.Box("port-wall-" + walls.Count, VisualIds.PortWall,
                    line + (isAlongX ? new Vector2(middle, 0f) : new Vector2(0f, middle)),
                    isAlongX ? new Vector2(length, settings.WallThickness) : new Vector2(settings.WallThickness, length),
                    0f, height));
            }
        }
    }
}
