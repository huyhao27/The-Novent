using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>
    /// The game camera: orthographic, pitched down, no yaw, following one target with a little lag.
    /// Keeps the view height fixed and the frame between 16:9 and 21:9, adding black bars outside that.
    /// Per machine: each player's camera follows their own character, set from code with SetTarget.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GameCamera : MonoBehaviour
    {
        [SerializeField] private GameCameraConfig _config;

        [Tooltip("Optional target to follow from the start. Code normally calls SetTarget.")]
        [SerializeField] private Transform _target;

        private Camera _camera;
        private Camera _barsCamera;
        private Vector3 _followVelocity;
        private int _screenWidth;
        private int _screenHeight;

        public Transform Target => _target;

        /// <summary>Follow a new target. Snaps there unless asked to glide, so a respawn never pans across the map.</summary>
        public void SetTarget(Transform target, bool snap = true)
        {
            _target = target;
            if (snap)
            {
                SnapToTarget();
            }
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_config == null)
            {
                Debug.LogError($"{name}: GameCamera needs a GameCameraConfig.", this);
                enabled = false;
                return;
            }
            _camera.orthographic = true;
            _barsCamera = CreateBarsCamera();
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void LateUpdate()
        {
            ApplyFrame();
            if (_target == null)
            {
                return;
            }
            var desired = GameCameraMath.Position(_target.position, _config.Pitch, _config.Distance);
            var position = Vector3.SmoothDamp(transform.position, desired, ref _followVelocity, _config.SmoothTime);
            transform.SetPositionAndRotation(position, GameCameraMath.Rotation(_config.Pitch));
        }

        private void SnapToTarget()
        {
            if (_target == null || _config == null)
            {
                return;
            }
            _followVelocity = Vector3.zero;
            transform.SetPositionAndRotation(
                GameCameraMath.Position(_target.position, _config.Pitch, _config.Distance),
                GameCameraMath.Rotation(_config.Pitch));
        }

        private void ApplyFrame()
        {
            // Config edits in Play show at once; the viewport only needs work when the window changes.
            _camera.orthographicSize = _config.ViewHeight * 0.5f;
            if (Screen.width == _screenWidth && Screen.height == _screenHeight)
            {
                return;
            }
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            var viewport = GameCameraMath.Viewport(
                (float)_screenWidth / Mathf.Max(1, _screenHeight), _config.MinAspect, _config.MaxAspect);
            _camera.rect = viewport;
            _barsCamera.enabled = viewport != new Rect(0f, 0f, 1f, 1f);
        }

        // Outside a reduced viewport nothing is drawn, so the old frame would show through; a camera that
        // renders nothing but clears to black fills the bars.
        private Camera CreateBarsCamera()
        {
            var bars = new GameObject("LetterboxBars").AddComponent<Camera>();
            bars.transform.SetParent(transform, false);
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
            bars.cullingMask = 0;
            bars.depth = _camera.depth - 1f;
            bars.enabled = false;
            return bars;
        }
    }
}
