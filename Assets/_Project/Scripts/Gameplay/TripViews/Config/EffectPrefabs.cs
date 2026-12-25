using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Effects made by an artist. An empty slot plays the rows of VfxProfile.csv; a prefab comes from
    /// PoolService and goes back after Seconds.
    /// </summary>
    [Serializable]
    public sealed class EffectPrefabs
    {
        public GameObject Muzzle;
        public GameObject Hit;
        public GameObject NodeBroken;
        public GameObject CreatureDied;
        public GameObject CreatureCaptured;
        public GameObject Dash;

        [Min(0.1f)] public float Seconds = 2f;
    }
}
