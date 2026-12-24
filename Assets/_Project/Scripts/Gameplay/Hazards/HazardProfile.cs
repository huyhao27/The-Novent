namespace Novent.Gameplay.Hazards
{
    /// <summary>One hazard type: its HazardProfile and HazardMotion rows together.</summary>
    public sealed class HazardProfile
    {
        public string Id { get; set; }

        /// <summary>Travels from Start to End over and over; otherwise it switches on and off in place.</summary>
        public bool IsDrifting { get; set; }

        /// <summary>A vent: pushes steadily along Start–End and never counts as a hit.</summary>
        public bool IsFlow { get; set; }

        /// <summary>Radius of the drifting body, or half the width of the strip, u.</summary>
        public float HalfWidth { get; set; }

        public float WarningSeconds { get; set; }

        public float ActiveSeconds { get; set; }

        /// <summary>Between two activations or passes; the warning is its last part.</summary>
        public float RestSeconds { get; set; }

        /// <summary>u/s along the path.</summary>
        public float MoveSpeed { get; set; }

        public float OxygenDamage { get; set; }

        /// <summary>u/s.</summary>
        public float PushSpeed { get; set; }

        public float PushSeconds { get; set; }

        public float StunSeconds { get; set; }

        /// <summary>Shortest time between two hits on the same player when MaxHitsPerActivation is 0.</summary>
        public float HitIntervalSeconds { get; set; }

        /// <summary>0 = limited by HitIntervalSeconds instead.</summary>
        public int MaxHitsPerActivation { get; set; }
    }
}
