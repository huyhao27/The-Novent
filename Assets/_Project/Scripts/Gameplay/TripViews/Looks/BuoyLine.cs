using System.Collections.Generic;
using Novent.Gameplay.Shared.Expedition;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A guide lamp: sunk in the floor of the mooring, or clamped on a cable out in space.</summary>
    public readonly struct GuideLamp
    {
        public GuideLamp(Vector2 position, bool isInFloor)
        {
            Position = position;
            IsInFloor = isInFloor;
        }

        public Vector2 Position { get; }

        public bool IsInFloor { get; }
    }

    /// <summary>Where the lamps of the way home stand (web 164, render/cua-tron.mjs): along both long sides.</summary>
    public static class BuoyLine
    {
        private const float FirstAt = 3f;
        private const float Inset = 0.4f;
        // Clear of the rim of the door.
        private const float DoorClear = 2.6f;
        // The stretch of the inner side that lies on the floor of the mooring, as BEN-EMBER is painted.
        private const float FloorFrom = 31.6f;
        private const float FloorTo = 41f;
        // Past this the grating holds two Oxy bottles, so the floor lamps step back.
        private const float BottlesFrom = 37f;
        private const float BottlesStep = 2f;

        public static List<GuideLamp> Sites(Rect corridor, DoorNumbers door)
        {
            var sites = new List<GuideLamp>();
            for (var z = corridor.yMin + FirstAt; z < corridor.yMax; z += door.LampSpacing)
            {
                foreach (var x in new[] { corridor.xMin + Inset, corridor.xMax - Inset })
                {
                    var isInFloor = x > corridor.xMax - 1f && z > FloorFrom && z < FloorTo;
                    var at = new Vector2(x, isInFloor && z > BottlesFrom ? z - BottlesStep : z);
                    if (Vector2.Distance(at, door.Position) >= DoorClear)
                    {
                        sites.Add(new GuideLamp(at, isInFloor));
                    }
                }
            }
            return sites;
        }

        /// <summary>A wave of light runs towards the door; with reduced motion every lamp stays lit.</summary>
        public static bool IsLit(float z, DoorNumbers door, float time, bool isCalm)
        {
            return isCalm || (Mathf.Abs(z - door.Position.y) + door.WaveSpeed * time) % door.WaveGap < door.WaveGap / 2f;
        }
    }
}
