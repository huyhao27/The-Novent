using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    [CreateAssetMenu(menuName = "Novent/Config/Station Layout", fileName = "StationLayout")]
    public sealed class StationLayout : ScriptableObject
    {
        [SerializeField] private StationLayoutSettings _settings = new();

        public StationLayoutSettings Settings => _settings;
    }
}
