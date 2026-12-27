using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// Pictures of upgraded tools. The catalog binds a tool id to its first picture only, so the
    /// second one is asked for by its own name.
    /// </summary>
    public static class HeldToolArt
    {
        private const int UpgradedLevel = 2;

        private static readonly Dictionary<string, string> s_upgraded = new()
        {
            ["TOL-601"] = "TOL-601_PlasmaTether_Tier2_Held",
            ["TOL-602"] = "TOL-602_StasisGun_Tier2_Held",
            ["TOL-603"] = "TOL-603_PlasmaRifle_Tier2_Held",
            ["TOL-604"] = "TOL-604_MiningDrill_Tier2_Held",
            ["TOL-605"] = "TOL-605_ThermalCutter_Tier2_Held",
            ["TOL-606"] = "TOL-606_SalvageCutter_Tier2_Held"
        };

        /// <summary>Catalog id of the upgraded look, or null when the tool looks the same at this level.</summary>
        public static string UpgradedOf(string toolId, int level)
        {
            return level >= UpgradedLevel && toolId != null && s_upgraded.TryGetValue(toolId, out var id) ? id : null;
        }
    }
}
