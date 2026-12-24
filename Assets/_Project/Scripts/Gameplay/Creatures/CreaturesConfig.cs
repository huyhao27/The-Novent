using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    [CreateAssetMenu(menuName = "Novent/Config/Creatures", fileName = "CreaturesConfig")]
    public sealed class CreaturesConfig : ScriptableObject
    {
        [SerializeField] private CreaturesSettings _settings = new();

        public CreaturesSettings Settings => _settings;
    }
}
