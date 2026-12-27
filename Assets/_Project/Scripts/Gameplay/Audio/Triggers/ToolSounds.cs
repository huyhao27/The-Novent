using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Audio
{
    /// <summary>Which sound a tool makes; null = none.</summary>
    public static class ToolSounds
    {
        private const string ThermalCutter = "TOL-605";
        private const string SalvageCutter = "TOL-606";

        public static string ShotOf(string toolId)
        {
            return toolId switch
            {
                GameIds.PlasmaTether => SoundIds.TetherFire,
                GameIds.StasisGun => SoundIds.StasisFire,
                GameIds.PlasmaRifle => SoundIds.RifleFire,
                _ => null
            };
        }

        /// <summary>One bite into a node.</summary>
        public static string BiteOf(string toolId)
        {
            return toolId switch
            {
                GameIds.MiningDrill => SoundIds.MineDrill,
                ThermalCutter => SoundIds.MineThermal,
                SalvageCutter => SoundIds.MineSalvage,
                _ => null
            };
        }
    }
}
