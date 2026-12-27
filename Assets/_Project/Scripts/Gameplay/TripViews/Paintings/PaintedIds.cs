using System;
using System.Collections.Generic;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Names of the painted places of a trip.</summary>
    public static class PaintedIds
    {
        /// <summary>The mooring at Ember.</summary>
        public const string Mooring = "BEN-EMBER";

        /// <summary>Background of the channels between the areas of the belt.</summary>
        public const string Channels = "LM-KEEL";

        /// <summary>The hull around the rooms of Cinder.</summary>
        public const string CinderHull = "CINDER-OUTSIDE";

        /// <summary>The hollow inside The Keel: its floor and its light.</summary>
        public const string Keel = "KEEL";

        public static readonly string[] Areas = { Keel, "VG1", "VG2", "VG3", "VG4", "VG5", "VG6", "VG7", "VG8" };

        // What lies behind each door of Cinder.
        private static readonly Dictionary<string, string[]> s_behind = new()
        {
            { "D1", new[] { "C5" } },
            { "D2", new[] { "C6", "C7" } },
            { "D3", new[] { "C7" } }
        };

        public static string[] Behind(string doorId)
        {
            return s_behind.TryGetValue(doorId, out var rooms) ? rooms : Array.Empty<string>();
        }
    }
}
