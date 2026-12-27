using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// The light of the port hall. The tables place its lamps in the hall as it lies in the station; the
    /// trading hour has a floor of its own, larger and turned, so the lamps move along with their machines.
    /// </summary>
    public static class PortPlace
    {
        public const string Id = "KH07-da-sua";

        // The hall in the station, seen from the camera: middle and size, u to the right and away.
        private static readonly Vector2 s_hallCenter = new(10.07f, -0.19f);
        private static readonly Vector2 s_hallSize = new(10f, 7.2f);

        /// <summary>Null when the tables do not know the port.</summary>
        public static SceneLightDef Read(IContentDatabase content, Rect floor)
        {
            var row = RowOf(content, Id);
            return row == null ? null : new SceneLightDef(row,
                Lamps(content, Id, lamp => new MovedRow(lamp, ToFloor(new Vector2(lamp.Float("X"), lamp.Float("Z")), floor))));
        }

        /// <summary>The row of SceneLight.csv, or null.</summary>
        public static ITableRow RowOf(IContentDatabase content, string id)
        {
            foreach (var row in content.Rows("SceneLight"))
            {
                if (row.Id == id)
                {
                    return row;
                }
            }
            return null;
        }

        /// <param name="place">May put a lamp somewhere else.</param>
        public static List<LightSourceDef> Lamps(IContentDatabase content, string id, Func<ITableRow, ITableRow> place)
        {
            var flickers = new Dictionary<string, LightFlickerDef>();
            foreach (var row in content.Rows("LightFlicker"))
            {
                flickers[row.Id] = new LightFlickerDef(row);
            }
            var lamps = new List<LightSourceDef>();
            foreach (var row in content.Rows("LightSource"))
            {
                if (row.Text("SceneLightID") == id)
                {
                    flickers.TryGetValue(row.Text("FlickerKind"), out var flicker);
                    lamps.Add(new LightSourceDef(place(row), flicker ?? LightFlickerDef.Steady));
                }
            }
            return lamps;
        }

        /// <summary>From the hall in the station to the floor of the trading hour.</summary>
        public static Vector2 ToFloor(Vector2 station, Rect floor)
        {
            var seen = new Vector2(Vector2.Dot(station, IsoView.PlaneRight), Vector2.Dot(station, IsoView.PlaneAway)) - s_hallCenter;
            return floor.center + Vector2.Scale(seen, new Vector2(floor.width / s_hallSize.x, floor.height / s_hallSize.y));
        }
    }
}
