using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    [CreateAssetMenu(menuName = "Novent/Trip View Config", fileName = "TripViewConfig")]
    public sealed class TripViewConfig : ScriptableObject
    {
        [SerializeField] private TripViewSettings _settings = new();

        public TripViewSettings Settings => _settings;
    }
}
