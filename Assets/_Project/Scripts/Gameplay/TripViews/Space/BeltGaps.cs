using System;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Where the painting of the belt has a floor, where one looks through it, and where a hull lies below.</summary>
    public sealed class BeltGaps
    {
        private readonly byte[] _floor;
        private readonly byte[] _hull;

        public BeltGaps()
            : this(Convert.FromBase64String(BeltGapData.Floor), Convert.FromBase64String(BeltGapData.Hull))
        {
        }

        public BeltGaps(byte[] floor, byte[] hull)
        {
            _floor = floor;
            _hull = hull;
        }

        public bool HasFloor(Vector2 plane)
        {
            return HasFloorAt(IsoView.ToScreen(plane));
        }

        /// <param name="screen">u from the spot of the world origin.</param>
        public bool HasFloorAt(Vector2 screen)
        {
            return Has(_floor, screen);
        }

        /// <param name="depth">Of the hull below the play plane, u.</param>
        public bool HasHull(Vector2 plane, float depth)
        {
            return Has(_hull, IsoView.ToScreen(plane, -depth));
        }

        private static bool Has(byte[] bits, Vector2 screen)
        {
            var column = Mathf.FloorToInt((screen.x - BeltGapData.Left) / BeltGapData.SquareSize);
            var row = Mathf.FloorToInt((BeltGapData.Top - screen.y) / BeltGapData.SquareSize);
            if (column < 0 || row < 0 || column >= BeltGapData.Columns || row >= BeltGapData.Rows)
            {
                return false;
            }

            var index = row * BeltGapData.Columns + column;
            return (bits[index >> 3] >> (index & 7) & 1) != 0;
        }
    }
}
