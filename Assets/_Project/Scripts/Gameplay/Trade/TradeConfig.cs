using UnityEngine;

namespace Novent.Gameplay.Trade
{
    [CreateAssetMenu(menuName = "Novent/Config/Trade", fileName = "TradeConfig")]
    public sealed class TradeConfig : ScriptableObject
    {
        [SerializeField] private TradeSettings _settings = new();

        public TradeSettings Settings => _settings;
    }
}
