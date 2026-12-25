using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>Colours as the design tables write them: #RRGGBB.</summary>
    public static class HexColor
    {
        public static Color Parse(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#' ||
                !int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            {
                return fallback;
            }

            return new Color((rgb >> 16) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);
        }

        /// <summary>A few colours stretched to an even row of steps, so drawing only picks one.</summary>
        public static Color[] Ramp(IReadOnlyList<string> hexes, int steps)
        {
            var ramp = new Color[steps];
            for (var i = 0; i < steps; i++)
            {
                if (hexes.Count == 0)
                {
                    ramp[i] = Color.white;
                    continue;
                }

                var place = i / (float)(steps - 1) * (hexes.Count - 1);
                var first = Mathf.FloorToInt(place);
                var second = Mathf.Min(first + 1, hexes.Count - 1);
                ramp[i] = Color.Lerp(Parse(hexes[first], Color.white), Parse(hexes[second], Color.white), place - first);
            }

            return ramp;
        }
    }
}
