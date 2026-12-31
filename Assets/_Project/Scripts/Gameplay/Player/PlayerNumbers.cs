using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Balance numbers of the local player, filled from the design tables by PlayerNumbersReader. The
    /// values here are the level 0 rows, so rules can be tested without content files.
    /// </summary>
    public sealed class PlayerNumbers
    {
        // PlayerMovement, PlayerExtra: u, seconds
        public float Acceleration = 18f;
        public float ReverseMultiplier = 1.5f;
        public float Deceleration = 12f;
        /// <summary>Coasting to a stop after the keys are let go, when nothing outside is pushing.</summary>
        public float ReleaseDeceleration = 16f;
        public float CornerCorrection = 0.25f;
        /// <summary>Cap on vents and knockback together. The open rim is not capped: it must win.</summary>
        public float ExternalSpeedCap = 12f;
        public float BodyRadius = 0.4f;
        public float StuckEjectSeconds = 2f;

        // DashProfile (the cooldown comes with the suit, FlyerStats)
        public float DashSpeed = 15f;
        public float DashSeconds = 0.22f;
        public float DashOxygenCost = 4f;
        public float DashInvulnerableSeconds = 0.2f;

        // OxygenProfile, EnvironmentProfile, OxyWarningProfile, OxygenConsumable
        public float OxygenPerSecond = 1f;
        public float EnvironmentMultiplier = 1f;
        public float HalfWarningRatio = 0.5f;
        public float LowWarningRatio = 0.25f;
        public float CriticalWarningRatio = 0.1f;
        /// <summary>Share of the tank that bottles may give back in one trip.</summary>
        public float BottleRestoreRatio = 0.25f;

        // OxygenDistance (x = u from the airlock, y = drain multiplier), OxygenHudRule
        public Vector2[] OxygenByDistance = { new(80f, 1f), new(240f, 1.1f), new(480f, 1.25f) };
        public float OneMarkMultiplier = 1.1f;
        public float TwoMarkMultiplier = 1.2f;

        // TowProfile
        public float TowAttachRange = 1.5f;
        public float TowAttachSeconds = 0.4f;
        public float RopeLength = 3f;
        public float TowSpeedMultiplier = 0.625f;
        public float TowOxygenMultiplier = 1.25f;
        public float DockRadius = 3f;

        // StationMovement: u/s, seconds, degrees per second
        public float WalkSpeed = 1.4f;
        public float JogSpeed = 2.3f;
        /// <summary>A direction held this long turns the walk into a jog.</summary>
        public float JogDelaySeconds = 1f;
        public float JogBlendSeconds = 0.3f;
        public float PortSpeed = 4.75f;
        public float CarrySpeedRatio = 0.85f;
        public float WalkAcceleration = 16.7f;
        public float WalkDeceleration = 25f;
        public float WalkTurnSpeed = 540f;
        /// <summary>Double steps per second at WalkSpeed, and from JogSpeed up.</summary>
        public float WalkCadence = 1.6f;
        public float StrideCadence = 2f;
    }
}
