using System;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>Numbers of what triggers a sound.</summary>
    [Serializable]
    public sealed class CueSettings
    {
        [Header("Oxy")]
        [Tooltip("Shares of Oxy at which the breathing gets faster.")]
        public float LowOxygen = 0.5f;
        public float CriticalOxygen = 0.25f;
        public float EmergencyOxygen = 0.1f;
        [Tooltip("Seconds between beeps below the critical and the emergency share.")]
        public float CriticalBeepSeconds = 1.5f;
        public float EmergencyBeepSeconds = 0.7f;

        [Header("Flight")]
        [Tooltip("Units per second at which the thrusters are at full volume.")]
        public float FullThrustSpeed = 5f;
        [Tooltip("Units per second below which they are silent.")]
        public float MinThrustSpeed = 0.3f;
        [Tooltip("Braking from less than this is silent.")]
        public float MinBrakeSpeed = 1f;
        [Tooltip("Oxy lost at once that makes a hit a heavy one.")]
        public float HeavyHitOxygen = 15f;
        public float LightHitVolume = 0.7f;
        [Tooltip("Pitch gained by the tether until the capture is done.")]
        public float TetherPitchRise = 0.35f;
        [Tooltip("Seconds the tether must slip before it is heard.")]
        public float SlipDelay = 0.15f;
        [Tooltip("Seconds between two sounds for crossing into another area.")]
        public float ZoneGapSeconds = 20f;
        public float BagFullGapSeconds = 5f;
        [Tooltip("Seconds between two alerts of the same species.")]
        public float AlertGapSeconds = 0.8f;

        [Header("On foot")]
        public float RunStepVolume = 1.3f;

        [Header("Station")]
        [Tooltip("Seconds from falling asleep to the sound of the next morning.")]
        public float NightSeconds = 2.2f;
        public float NightHum = 0.3f;
        public float MorningVolume = 0.7f;

        [Header("Port")]
        [Tooltip("Share of patience left that counts as fast service.")]
        public float FastServiceShare = 2f / 3f;
        [Tooltip("Pitch gained per ship served fast in a row.")]
        public float StreakPitch = 0.06f;
        public int MaxStreak = 5;
        [Tooltip("Share of patience left at which the port warns that a ship is about to leave.")]
        public float LeavingShare = 0.25f;
        [Tooltip("The same for the tutorial's ship, which only complains.")]
        public float TutorialWaitShare = 0.5f;

        [Header("UI")]
        public float HoverVolume = 0.4f;

        [Header("Voice")]
        [Tooltip("Seconds before a message of the same kind is spoken again.")]
        public float LineGapSeconds = 20f;
    }
}
