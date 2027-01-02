using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Visuals;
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
    public sealed class GameCamera : MonoBehaviour, ICameraRig, IAimProjector, ICameraFilm
    {
        [Tooltip("Empty = built-in numbers.")]
        [SerializeField] private CameraConfig _config;

        [Tooltip("Clears the side bars on very wide screens; draws nothing.")]
        [SerializeField] private Camera _barsCamera;

        private CameraSettings _settings;
        private CameraFollow _follow;
        private CameraShake _shake;
        private CameraZoom _zoom;
        private CapturePull _pull;
        private CameraFilm _film;
        private IGameInput _input;
        private IPlayerCommands _commands;
        private int _filmStartFrame;
        private float _dialogueShare;
        private Vector2? _dialoguePartner;
        private Vector2 _dialogueOffset;
        private Vector3 _normalCameraPosition;
        private float _normalSize;
        private Vector2 _normalFocus;
        private Vector2 _focus;
        private Camera _camera;
        private ICameraTarget _target;
        private float _screenAspect;
        private bool _isRegistered;

        public Vector2 Focus => _focus;

        public Vector2 HalfView => CameraFraming.HalfView(_camera.orthographicSize, _screenAspect, CameraSettings.MaxAspect);

        public Vector2 NormalHalfView => CameraFraming.HalfView(_normalSize, _screenAspect, CameraSettings.MaxAspect);
        public Vector2 NormalFocus => _normalFocus;

        public bool IsPlaying => _film.IsPlaying;
        public string Title => _film.Title;
        public float BarShare => _settings.FilmBarShare;
        public float TitleBottomShare => _settings.FilmTitleBottomShare;
        public float TitleHeightShare => _settings.FilmTitleHeightShare;
        public BossFallFrame? BossFall => _film.BossFall;
        public float DiscoveryRange => _settings.FilmDiscoveryRange;
        public float ChaseRange => _settings.FilmChaseRange;
        public float AirlockRange => _settings.FilmAirlockRange;
        public float PlaceCooldown => _settings.FilmPlaceCooldown;

        private float FilmAspect => Mathf.Min(_screenAspect, CameraSettings.MaxAspect);

        public float YawDegrees => IsoView.YawDegrees;

        public void Follow(ICameraTarget target)
        {
            Interrupt();
            _target = target;
            _dialogueShare = 0f;
            _dialoguePartner = null;
            _dialogueOffset = Vector2.zero;
            _pull.Reset();
        }

        public void Snap()
        {
            Interrupt();
            _pull.Reset();
            _follow.Snap(_target?.Position ?? _follow.Focus);
            Place();
        }

        public void SetBounds(Rect? bounds)
        {
            _follow.Bounds = bounds;
        }

        public void SetSize(float size, float seconds = 0f)
        {
            var isInstant = ViewComfort.Current.IsMotionReduced;
            _zoom.MoveTo(size > 0f ? size : _settings.Size, isInstant ? 0f : seconds);
            Place();
        }

        public void Shake(float distance, float seconds)
        {
            _shake.Shake(distance * ShakeScale, seconds);
        }

        public void Kick(Vector2 offset, float seconds)
        {
            _shake.Kick(offset * ShakeScale, seconds);
        }

        public void Hold(in CaptureShot shot)
        {
            _pull.Hold(shot);
        }

        public void LetGo(bool isCaught)
        {
            _pull.LetGo(isCaught);
        }

        public bool TryGetPointerOnPlane(Vector2 screenPoint, out Vector2 planePoint)
        {
            if (_film.HasFrame)
            {
                // A skipped shot can still be easing back while the player aims.
                var viewport = _camera.pixelRect;
                var up = (2f * (screenPoint.y - viewport.y) / viewport.height - 1f) * _normalSize;
                var right = (2f * (screenPoint.x - viewport.x) / viewport.width - 1f) * _normalSize * FilmAspect;
                var origin = _normalCameraPosition + IsoView.Right * right + IsoView.Up * up;
                return CameraFraming.TryHitPlane(origin, IsoView.Forward, out planePoint);
            }
            var ray = _camera.ScreenPointToRay(screenPoint);
            return CameraFraming.TryHitPlane(ray.origin, ray.direction, out planePoint);
        }

        public bool WatchPlace(string id, string title, Vector2 point, Vector2 player, float seconds, bool isPictureReady)
        {
            if (!_film.IsPlaceReady(id, seconds, id != null && !_film.HasFrame && CanPlayFilm && IsFlightFilmAllowed) || !isPictureReady)
            {
                return false;
            }

            _film.OpenPlace(VisibleFrame(), PlayerFrame(player), point, player, title, FilmAspect);
            BeginFilm();
            return true;
        }

        public void ShowBossFall(Vector2 point, Vector2 player, MapScene scene)
        {
            if (!CanPlayFilm || !IsFlightFilmAllowed)
            {
                return;
            }

            var body = BossFilmLanding.Find(scene, point);
            _film.OpenBoss(VisibleFrame(), PlayerFrame(player), point, body.Center, FilmAspect, body.IsMirrored);
            BeginFilm();
        }

        public void Interrupt(bool easeBack = false)
        {
            var wasPlaying = _film.IsPlaying;
            _film.Stop(easeBack);
            if (wasPlaying)
            {
                RestorePlayerFrame();
            }
        }

        private void BeginFilm()
        {
            _filmStartFrame = Time.frameCount;
            if (_input == null)
            {
                Services.TryGet(out _input);
            }
            if (_commands == null)
            {
                Services.TryGet(out _commands);
            }
            _input?.SetCameraFilmInput(true);
            _pull.Reset();
        }

        private void RestorePlayerFrame()
        {
            _input?.SetCameraFilmInput(false);
            _commands?.ResetAfterCameraFilm();
            _pull.Reset();
            if (_target != null)
            {
                _follow.Snap(_target.Position);
            }
        }

        private CameraFilm.Frame VisibleFrame() => new(_focus, _camera.orthographicSize);

        private CameraFilm.Frame PlayerFrame(Vector2 player) => new(CameraFraming.Clamp(player, _follow.Bounds), _zoom.Size);

        private static bool IsMotionReduced => ViewComfort.Current.IsMotionReduced;
        private static bool CanPlayFilm => !Application.isMobilePlatform && !IsMotionReduced;

        // The outside shots take flight input and are safe only while the simulation can pause.
        public static bool CanPlayFlightFilm(INetSession session) => INetSession.IsAlone(session);

        private static bool IsFlightFilmAllowed =>
            CanPlayFlightFilm(Services.TryGet(out INetSession session) ? session : null);

        private float ShakeScale => ViewComfort.Current.IsMotionReduced ? 0f : _settings.ShakeScale;

        private void Awake()
        {
            _settings = _config != null ? _config.Settings : new CameraSettings();
            _follow = new CameraFollow(_settings);
            _shake = new CameraShake();
            _pull = new CapturePull(_settings.Capture);
            Services.TryGet(out ISimulation simulation);
            _film = new CameraFilm(_settings, simulation);
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _zoom = new CameraZoom(_settings.Size);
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
            Services.Register<ICameraFilm>(this);
            _isRegistered = true;
        }

        private void Update()
        {
            if (_film.HasFrame && !IsFlightFilmAllowed)
            {
                Interrupt();
            }
            _film.RefreshPause();
        }

        private void OnDisable()
        {
            Interrupt();
        }

        private void LateUpdate()
        {
            FitScreen();
            if (_target != null)
            {
                _follow.Step(_target.Position, _target.LookAhead, Time.deltaTime);
            }
            _shake.Step(Time.deltaTime);
            _zoom.Step(Time.deltaTime);
            _pull.Step(Time.deltaTime);

            var wasPlaying = _film.IsPlaying;
            if (IsMotionReduced && _film.HasFrame)
            {
                Interrupt();
            }
            else if (_film.HasFrame && _target != null)
            {
                var player = _target.Position;
                if (Time.frameCount != _filmStartFrame)
                {
                    if (!_film.TrySkip(_input?.WasCameraFilmSkipPressed == true))
                    {
                        var live = wasPlaying ? PlayerFrame(player) : new CameraFilm.Frame(_follow.Focus, _zoom.Size);
                        _film.Step(Time.unscaledDeltaTime, live, player);
                    }

                    if (wasPlaying && !_film.IsPlaying)
                    {
                        RestorePlayerFrame();
                    }
                }
            }

            StepDialogue(Time.unscaledDeltaTime);
            Place();
        }

        private void OnDestroy()
        {
            Interrupt();
            if (_isRegistered)
            {
                Services.Unregister<ICameraFilm>();
                Services.Unregister<ICameraRig>();
                Services.Unregister<IAimProjector>();
            }
        }

        private void StepDialogue(float seconds)
        {
            if (_target is not IDialogueCameraTarget dialogue || !CanPlayFilm)
            {
                _dialogueShare = 0f;
                _dialoguePartner = null;
                _dialogueOffset = Vector2.zero;
                return;
            }

            var partner = dialogue.Partner;
            if (partner.HasValue)
            {
                _dialoguePartner = partner;
            }
            var zoomTravel = Mathf.Max(_settings.DialogueTravel,
                1.5f * _zoom.Size * (1f - _settings.DialogueSizeRatio) / _settings.FilmZoomRate);
            _dialogueShare = Mathf.MoveTowards(_dialogueShare, partner.HasValue ? 1f : 0f,
                Mathf.Min(seconds, _settings.DialogueMaxStep) / zoomTravel);
            var focus = DialogueFocus();
            var halfView = CameraFraming.HalfView(DialogueSize(), _screenAspect, CameraSettings.MaxAspect);
            _dialogueOffset = Vector2.Lerp(_dialogueOffset, dialogue.SpeakerOffset(focus, halfView),
                seconds / _settings.DialogueOffsetTime);
        }

        private Vector2 DialogueFocus()
        {
            var focus = _follow.Focus;
            return _dialoguePartner.HasValue && _target is IDialogueCameraTarget dialogue
                ? Vector2.Lerp(focus, dialogue.DialogueCenter(_dialoguePartner.Value),
                    Mathf.SmoothStep(0f, 1f, _dialogueShare))
                : focus;
        }

        private float DialogueSize()
        {
            return Mathf.SmoothStep(_zoom.Size, _zoom.Size * _settings.DialogueSizeRatio, _dialogueShare);
        }

        private void Place()
        {
            _focus = _pull.Focus(_follow.Focus, _follow.Bounds);
            var player = _target?.Position ?? _focus;
            var halfView = CameraFraming.HalfView(_zoom.Size, _screenAspect, CameraSettings.MaxAspect);
            var size = _zoom.Size / (1f + _pull.SafeZoom(_focus, player, halfView, IsMotionReduced));
            var tremble = _shake.ScreenOffset + _pull.ScreenOffset * ShakeScale;
            var normal = (_focus + _shake.PlaneOffset).ToWorld() + IsoView.Right * tremble.x + IsoView.Up * tremble.y;
            _normalCameraPosition = IsoView.PushBack(normal, -_settings.Distance);
            _normalSize = size;
            _normalFocus = _focus;

            if (_film.HasFrame)
            {
                _focus = _film.Current.Focus;
                size = _film.Current.Size;
            }
            else if (_dialogueShare > 0f || _dialogueOffset != Vector2.zero)
            {
                _focus = DialogueFocus() + _dialogueOffset;
                size = DialogueSize();
            }
            var look = _film.HasFrame ? _focus.ToWorld() : normal + (_focus - _normalFocus).ToWorld();
            _camera.orthographicSize = size;
            if (!float.IsFinite(look.x + look.y + look.z))
            {
                // Seen once and not traced: say which part broke, and go on from the last good picture.
                Debug.LogError($"Camera has no valid place: focus {_focus}, target {_target?.Position}, " +
                    $"look ahead {_target?.LookAhead}, tremble {tremble}, push {_shake.PlaneOffset}, step {Time.deltaTime}.", this);
                CameraFraming.TryHitPlane(transform.position, IsoView.Forward, out var last);
                _pull.Reset();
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
            _camera.rect = CameraFraming.Viewport(aspect, CameraSettings.MaxAspect);
            if (_barsCamera != null)
            {
                _barsCamera.enabled = aspect > CameraSettings.MaxAspect;
            }
        }
    }
}
