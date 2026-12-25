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
            foreach (var row in content.Rows("SceneLight"))
            {
                if (row.Id == Id)
                {
                    return new SceneLightDef(row, Lamps(content, floor));
                }
            }
            return null;
        }

        /// <summary>From the hall in the station to the floor of the trading hour.</summary>
        public static Vector2 ToFloor(Vector2 station, Rect floor)
        {
            var seen = new Vector2(Vector2.Dot(station, IsoView.PlaneRight), Vector2.Dot(station, IsoView.PlaneAway)) - s_hallCenter;
            return floor.center + Vector2.Scale(seen, new Vector2(floor.width / s_hallSize.x, floor.height / s_hallSize.y));
        }

        private static List<LightSourceDef> Lamps(IContentDatabase content, Rect floor)
        {
            var flickers = new Dictionary<string, LightFlickerDef>();
            foreach (var row in content.Rows("LightFlicker"))
            {
                flickers[row.Id] = new LightFlickerDef(row);
            }
            var lamps = new List<LightSourceDef>();
            foreach (var row in content.Rows("LightSource"))
            {
                if (row.Text("SceneLightID") == Id)
                {
                    flickers.TryGetValue(row.Text("FlickerKind"), out var flicker);
                    var place = ToFloor(new Vector2(row.Float("X"), row.Float("Z")), floor);
                    lamps.Add(new LightSourceDef(new MovedRow(row, place), flicker ?? LightFlickerDef.Steady));
                }
            }
            return lamps;
        }
    }
}
