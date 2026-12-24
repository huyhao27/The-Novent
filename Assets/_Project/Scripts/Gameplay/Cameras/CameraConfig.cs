using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    [CreateAssetMenu(menuName = "Novent/Camera Config", fileName = "CameraConfig")]
    public sealed class CameraConfig : ScriptableObject
    {
        [SerializeField] private CameraSettings _settings = new();

        public CameraSettings Settings => _settings;
    }
}
