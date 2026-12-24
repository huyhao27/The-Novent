using UnityEngine;

namespace Novent.Gameplay.Player
{
    [CreateAssetMenu(menuName = "Novent/Config/Player", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [SerializeField] private PlayerSettings _settings = new();

        public PlayerSettings Settings => _settings;
    }
}
