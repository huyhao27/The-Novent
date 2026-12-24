using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>State names understood by the visual catalog. Cached so per-frame callers never allocate.</summary>
    public static class VisualStates
    {
        public const string Default = "default";
        public const string Icon = "icon";
        public const string World = "world";
        public const string Held = "held";
        public const string Crack1 = "crack1";
        public const string Crack2 = "crack2";
        public const string Used = "used";
        public const string Off = "off";
        public const string On = "on";
        public const string Broken = "broken";
        public const string Cracked = "cracked";
        public const string Repaired = "repaired";
        public const string Attack2 = "Attack2";

        private static readonly string[] s_moods =
        {
            "Calm", "Alert", "Fleeing", "Chasing", "Telegraphing",
            "Attacking", "Recovering", "Struggling", "Stasis", "Dead"
        };

        // Vent art is drawn for eight directions, starting at +x and turning towards +z.
        private static readonly string[] s_vents = { "X", "XZ", "Z", "NXZ", "NX", "NXNZ", "NZ", "XNZ" };

        public static string OfMood(CreatureMood mood)
        {
            var index = (int)mood;
            return index >= 0 && index < s_moods.Length ? s_moods[index] : s_moods[0];
        }

        /// <summary>State of a vent nozzle blowing towards a plane direction.</summary>
        public static string OfVentDirection(Vector2 direction)
        {
            var octant = Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) / (Mathf.PI / 4f));
            return s_vents[(octant + s_vents.Length) % s_vents.Length];
        }
    }
}
