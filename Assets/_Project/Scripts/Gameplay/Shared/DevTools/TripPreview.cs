using UnityEngine;

namespace Novent.Gameplay.Shared.DevTools
{
    /// <summary>Local visual preview switches for the development overlay.</summary>
    public static class TripPreview
    {
        public static bool HasActorShadows { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            HasActorShadows = false;
        }
    }
}
