using UnityEngine;

namespace Novent.Gameplay.Gear
{
    [CreateAssetMenu(menuName = "Novent/Config/Gear", fileName = "GearConfig")]
    public sealed class GearConfig : ScriptableObject
    {
        [SerializeField] private GearSettings _settings = new();

        public GearSettings Settings => _settings;
    }
}
