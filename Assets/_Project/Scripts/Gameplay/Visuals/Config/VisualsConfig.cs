using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    [CreateAssetMenu(fileName = "VisualsConfig", menuName = "Novent/Config/Visuals")]
    public sealed class VisualsConfig : ScriptableObject
    {
        [SerializeField] private VisualsSettings _settings = new();

        public VisualsSettings Settings => _settings;
    }
}
