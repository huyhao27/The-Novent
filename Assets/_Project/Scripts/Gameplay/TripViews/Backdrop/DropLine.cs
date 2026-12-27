using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The dashed line from the local player down to its shadow: it tells how far the player floats above it.</summary>
    public static class DropLine
    {
        private const float ChevronHalfWidth = 0.065f;
        private const float ChevronHeight = 0.074f;

        private static readonly Vector3[] s_line = new Vector3[2];

        /// <param name="isFound">False = nothing below: the line ends in a tip pointing down.</param>
        /// <param name="spot">Where the shadow lies.</param>
        /// <param name="seat">Number of the player in the crew.</param>
        public static void Add(TripViewKit kit, Vector2 place, bool isFound, Vector2 spot, float depth, int seat)
        {
            var settings = kit.Settings.Ambient;
            var accents = kit.Settings.Colors.Players;
            var color = accents.Length > 0 ? accents[seat % accents.Length] : Color.white;
            color.a = settings.DropLineAlpha;
            s_line[0] = place.ToWorld();
            s_line[1] = isFound ? spot.ToWorld(-depth) : s_line[0] - IsoView.Up * settings.AbyssLine;
            DashedLine.Add(kit.Shapes, s_line, 2, false, settings.DropLineDash, settings.DropLineWidth, color);
            if (!isFound)
            {
                var tip = s_line[1];
                var up = tip + IsoView.Up * ChevronHeight;
                kit.Shapes.AddTopLine(up - IsoView.Right * ChevronHalfWidth, tip, settings.DropLineWidth, color);
                kit.Shapes.AddTopLine(up + IsoView.Right * ChevronHalfWidth, tip, settings.DropLineWidth, color);
            }
        }
    }
}
