using System;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>What equipment gives a player for this trip.</summary>
    [Serializable]
    public struct FlyerStats
    {
        /// <summary>Oxy at the start and the cap.</summary>
        public float MaxOxygen;

        /// <summary>u/s.</summary>
        public float MaxSpeed;

        /// <summary>Seconds.</summary>
        public float DashCooldown;

        /// <summary>1 = full damage taken.</summary>
        public float DamageMultiplier;

        public int CargoGrams;

        /// <summary>Share of the extra drain from distance that the suit removes, 0–1.</summary>
        public float DistanceOxyReduction;
    }
}
