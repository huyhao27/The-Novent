using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>
    /// The one camera every play scene uses. Registers itself as ICameraRig and IAimProjector while its
    /// scene is loaded, so other modules never look for a Camera.
    /// </summary>
    // Before default-order Awakes, so they can cache ICameraRig there.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera))]
    public sealed class GameCamera : MonoBehaviour, ICameraRig, IAimProjector
    {
        [Tooltip("Empty = built-in numbers.")]
        [SerializeField] private CameraConfig _config;

        [Tooltip("Clears the side bars on very wide screens; draws nothing.")]
        [SerializeField] private Camera _barsCamera;

        private CameraSettings _settings;
        private CameraFollow _follow;
        private CameraShake _shake;
        private Camera _camera;
        private ICameraTarget _target;
        private float _screenAspect;
        private bool _isRegistered;

        public Vector2 Focus => _follow.Focus;

        public Vector2 HalfView => CameraFraming.HalfView(_camera.orthographicSize, _screenAspect, _settings.MaxAspect);

        public float YawDegrees => IsoView.YawDegrees;

        public void Follow(ICameraTarget target)
        {
            _target = target;
        }

        public void Snap()
        {
            _follow.Snap(_target?.Position ?? _follow.Focus);
            Place();
        }

        public void SetBounds(Rect? bounds)
        {
            _follow.Bounds = bounds;
        }

        public void SetSize(float size)
        {
            _camera.orthographicSize = size > 0f ? size : _settings.Size;
        }

        public void Shake(float distance, float seconds)
        {
            _shake.Shake(distance * _settings.ShakeScale, seconds);
        }

        public void Kick(Vector2 offset, float seconds)
        {
            _shake.Kick(offset * _settings.ShakeScale, seconds);
        }

        public bool TryGetPointerOnPlane(Vector2 screenPoint, out Vector2 planePoint)
        {
            var ray = _camera.ScreenPointToRay(screenPoint);
            return CameraFraming.TryHitPlane(ray.origin, ray.direction, out planePoint);
        }

        private void Awake()
        {
            _settings = _config != null ? _config.Settings : new CameraSettings();
            _follow = new CameraFollow(_settings);
            _shake = new CameraShake();
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = _settings.Size;
            _camera.farClipPlane = Mathf.Max(_camera.farClipPlane, _settings.Distance * 3f);
            transform.rotation = Quaternion.Euler(IsoView.PitchDegrees, IsoView.YawDegrees, 0f);
            FitScreen();
            // Starts on what the scene view shows, so a scene without a target still has a picture.
            CameraFraming.TryHitPlane(transform.position, IsoView.Forward, out var start);
            _follow.Snap(start);
            Place();

            if (Services.TryGet<ICameraRig>(out _))
            {
                Debug.LogError($"Two GameCameras are active; {name} is ignored. Keep one per scene.", this);
                return;
            }
            Services.Register<ICameraRig>(this);
            Services.Register<IAimProjector>(this);
            _isRegistered = true;
        }

        private void LateUpdate()
        {
            FitScreen();
            if (_target != null)
            {
                _follow.Step(_target.Position, _target.LookAhead, Time.deltaTime);
            }
            _shake.Step(Time.deltaTime);
            Place();
        }

        private void OnDestroy()
        {
            if (_isRegistered)
            {
                Services.Unregister<ICameraRig>();
                Services.Unregister<IAimProjector>();
            }
        }

        private void Place()
        {
            var tremble = _shake.ScreenOffset;
            var look = (_follow.Focus + _shake.PlaneOffset).ToWorld() + IsoView.Right * tremble.x + IsoView.Up * tremble.y;
            if (!float.IsFinite(look.x + look.y + look.z))
            {
                // Seen once and not traced: say which part broke, and go on from the last good picture.
                Debug.LogError($"Camera has no valid place: focus {_follow.Focus}, target {_target?.Position}, " +
                    $"look ahead {_target?.LookAhead}, tremble {tremble}, push {_shake.PlaneOffset}, step {Time.deltaTime}.", this);
                CameraFraming.TryHitPlane(transform.position, IsoView.Forward, out var last);
                _follow.Snap(last);
                return;
            }
            transform.position = IsoView.PushBack(look, -_settings.Distance);
        }

        private void FitScreen()
        {
            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (Mathf.Approximately(aspect, _screenAspect))
            {
                return;
            }
            _screenAspect = aspect;
            _camera.rect = CameraFraming.Viewport(aspect, _settings.MaxAspect);
            if (_barsCamera != null)
            {
                _barsCamera.enabled = aspect > _settings.MaxAspect;
            }
        }
    }
}
