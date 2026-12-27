using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Finds the lamps that hang over a dock: those burn only while a ship lies there.</summary>
    public static class DockLamps
    {
        public const int None = -1;

        private const string Mark = "-neo-";

        /// <summary>By the end of a lamp's id in LightSource.csv, "-neo-1" being the first dock.</summary>
        public static int DockOf(string lampId)
        {
            var at = lampId.LastIndexOf(Mark, StringComparison.Ordinal);
            return at >= 0 && int.TryParse(lampId.Substring(at + Mark.Length), out var number) ? number - 1 : None;
        }

        /// <summary>
        /// By where a painted lamp shows on screen: paintings do not keep the names of their pieces.
        /// </summary>
        public static int DockAt(Vector2 onScreen, IPortLayout layout, PortViewsSettings settings)
        {
            var best = None;
            var nearest = settings.DockLampReach;
            for (var i = 0; i < layout.DockCount; i++)
            {
                var distance = Vector2.Distance(onScreen, IsoView.ToScreen(DockView.BerthOf(layout, i, settings)));
                if (distance <= nearest)
                {
                    best = i;
                    nearest = distance;
                }
            }
            return best;
        }
    }
}
