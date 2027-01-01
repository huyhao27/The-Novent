using System;
using UnityEngine;

namespace Novent.Gameplay.Expedition
{
    [Serializable]
    public sealed class RescueSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Seconds of suffocation without oxygen flowing (GDD 2.3.2).")]
        private float _suffocationSeconds = 12f;

        [SerializeField, Min(0f), Tooltip("Maximum distance to share oxygen, in u (GDD 2.3.2).")]
        private float _shareRange = 1.5f;

        [SerializeField, Min(0f), Tooltip("Oxygen points transferred per second (GDD 2.3.2).")]
        private float _transferRate = 10f;

        [SerializeField, Min(0.01f), Tooltip("Oxygen points needed to recover (GDD 2.3.2).")]
        private float _rescueThreshold = 30f;

        [SerializeField, Min(0f), Tooltip("Oxygen points reserved for the donor (GDD 2.3.2).")]
        private float _donorMinimum = 20f;

        [SerializeField, Min(0f), Tooltip("Seconds of damage immunity after rescue (GDD 2.3.2).")]
        private float _protectionSeconds = 2f;

        [SerializeField, Min(0f), Tooltip("Seconds to pick one Cargo unit after the crew stops flying.")]
        private float _keepChoiceSeconds = 15f;

        public float KeepChoiceSeconds => _keepChoiceSeconds;
        public float SuffocationSeconds => _suffocationSeconds;
        public float ShareRange => _shareRange;
        public float TransferRate => _transferRate;
        public float RescueThreshold => _rescueThreshold;
        public float DonorMinimum => _donorMinimum;
        public float ProtectionSeconds => _protectionSeconds;
    }
}
