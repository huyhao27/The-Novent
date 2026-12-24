using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    [CreateAssetMenu(menuName = "Novent/Config/Port Views", fileName = "PortViewsConfig")]
    public sealed class PortViewsConfig : ScriptableObject
    {
        [SerializeField] private PortViewsSettings _settings = new();

        public PortViewsSettings Settings => _settings;
    }
}
