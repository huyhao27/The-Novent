using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>
    /// Numbers for the game camera, from GDD v0.5 § II.3.9 Greybox Spec: "Camera: cao 10, rộng 17,8 ở tỉ lệ
    /// 16:9, mở ngang tới 21:9". Read-only at runtime; edit the asset in Configs/Camera.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Camera/Game Camera Config", fileName = "GameCameraConfig")]
    public sealed class GameCameraConfig : ScriptableObject
    {
        [Tooltip("Downward tilt, degrees. GDD: top-down 45° everywhere.")]
        [SerializeField, Range(10f, 90f)] private float _pitch = 45f;

        [Tooltip("Visible height of the view, u. GDD: 10 (1 u = character height).")]
        [SerializeField, Min(1f)] private float _viewHeight = 10f;

        [Tooltip("Narrowest aspect shown in full; narrower screens get black bars top and bottom. GDD: 16:9.")]
        [SerializeField, Min(0.5f)] private float _minAspect = 16f / 9f;

        [Tooltip("Widest aspect shown; wider screens get black bars left and right. GDD: up to 21:9.")]
        [SerializeField, Min(0.5f)] private float _maxAspect = 21f / 9f;

        [Tooltip("Time to catch up with the target, s. A little lag keeps the flight inertia readable.")]
        [SerializeField, Min(0f)] private float _smoothTime = 0.12f;

        [Tooltip("Distance from the target along the view direction, u. Orthographic: only keeps the scene inside the clip range.")]
        [SerializeField, Min(1f)] private float _distance = 30f;

        public float Pitch => _pitch;
        public float ViewHeight => _viewHeight;
        public float MinAspect => _minAspect;
        public float MaxAspect => _maxAspect;
        public float SmoothTime => _smoothTime;
        public float Distance => _distance;
    }
}
