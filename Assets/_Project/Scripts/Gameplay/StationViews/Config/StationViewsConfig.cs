using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    [CreateAssetMenu(menuName = "Novent/Config/Station Views", fileName = "StationViewsConfig")]
    public sealed class StationViewsConfig : ScriptableObject
    {
        [SerializeField] private StationViewsSettings _settings = new();

        public StationViewsSettings Settings => _settings;
    }
}
