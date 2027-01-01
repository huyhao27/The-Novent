using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Composition root of the Expedition scene: draws the running trip from the game's state, one view
    /// per concept. It decides nothing, so the trip runs the same without it.
    /// </summary>
    // After the camera has moved and before character rigs place their tools.
    [DefaultExecutionOrder(-60)]
    public sealed class TripStage : MonoBehaviour
    {
        [Tooltip("Empty = the built-in look.")]
        [SerializeField] private TripViewConfig _config;
        [Tooltip("Novent/Shape Decal: lines, rings, glows and the night.")]
        [SerializeField] private Shader _shapeShader;

        private readonly List<ITripView> _views = new();
        private TripViewSettings _settings;
        private TripContracts _game;
        private TripViewKit _kit;
        private TripCameraTarget _target;
        private TripCameraFilm _film;
        private GameObject _root;
        // Over, but still on screen: the player is sinking into the door and the scene has not changed yet.
        private bool _isHeld;

        private void Awake()
        {
            _settings = _config != null ? _config.Settings : new TripViewSettings();
            if (_shapeShader == null)
            {
                Debug.LogError($"{name}: TripStage needs the shader Novent/Shape Decal. Run Novent > Scenes > Rebuild Expedition.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleSceneChanged);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<PlayerHitEvent>.Subscribe(HandlePlayerHit);
            EventBus<OxygenWarningEvent>.Subscribe(HandleOxygenWarning);
        }

        private void Start()
        {
            // The usual way in: the trip started in the station and this scene was loaded for it.
            if (Services.TryGet<IExpedition>(out var expedition) && expedition.Current != null)
            {
                Begin();
            }
        }

        private void Update()
        {
            if (!_isHeld)
            {
                _film?.Step(Time.unscaledDeltaTime);
            }
        }

        private void LateUpdate()
        {
            if (_kit == null)
            {
                return;
            }
            if (_isHeld)
            {
                SinkHome();
                return;
            }
            var window = new ViewWindow(_game.Camera.Focus, _game.Camera.HalfView, _settings.WindowMargin);
            var frame = new TripFrame(Time.time, Time.deltaTime, _game.Simulation.InterpolationAlpha, window);
            _kit.LocalPosition = _target.Position;
            _kit.BeginFrame(frame.DeltaTime);
            for (var i = 0; i < _views.Count; i++)
            {
                _views[i].Refresh(frame);
            }
            _kit.EndFrame(frame);
        }

        private void OnDisable()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripSceneChangedEvent>.Unsubscribe(HandleSceneChanged);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<PlayerHitEvent>.Unsubscribe(HandlePlayerHit);
            EventBus<OxygenWarningEvent>.Unsubscribe(HandleOxygenWarning);
            End();
        }

        private void HandlePlayerHit(PlayerHitEvent e)
        {
            _film?.Hit(e.Player);
        }

        private void HandleOxygenWarning(OxygenWarningEvent e)
        {
            _film?.Hit(e.Player);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            Begin();
        }

        private void HandleSceneChanged(TripSceneChangedEvent e)
        {
            // The arrival at the start of a trip was already handled by TripStartedEvent.
            if (e.FromSceneId == null || _kit == null)
            {
                return;
            }
            Leave();
            Enter();
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            // Only a way home is cut (TripFlow); its scene change takes this stage away.
            if (e.Result.Outcome == TripOutcome.Returned && !e.Result.ByBeacon
                && Services.TryGet<ISceneFlow>(out var scenes) && scenes.Current == GameScene.Expedition)
            {
                _film?.Leave();
                _isHeld = true;
                return;
            }
            End();
        }

        // Everything else stands as it was in the last frame of the trip; only the door and who sinks move.
        private void SinkHome()
        {
            var window = new ViewWindow(_game.Camera.Focus, _game.Camera.HalfView, _settings.WindowMargin);
            var frame = new TripFrame(Time.time, Time.deltaTime, 1f, window);
            foreach (var view in _views)
            {
                if (view is RoundDoorView or PlayerView or AimView)
                {
                    view.Refresh(frame);
                }
            }
        }

        private void Begin()
        {
            End();
            _root = new GameObject("Trip");
            _root.transform.SetParent(transform, false);
            _game = new TripContracts();
            _kit = new TripViewKit(_game, _settings, _root.transform, _shapeShader, _game.Expedition.Current.IsNight);
            // Every trip begins at the airlock.
            _kit.Space.Home = _game.Map.Current.Spawn;
            _target = new TripCameraTarget(_game, _settings.Combat);
            if (_game.Film is { } film)
            {
                _film = new TripCameraFilm(_game, _target, film, _kit.Paintings);
            }
            TripViewSet.AddTo(_views, _kit);
            _game.Camera.Follow(_target);
            Enter();
        }

        private void Enter()
        {
            var scene = _game.Map.Current;
            _game.Camera.SetBounds(CameraLimits.Of(scene, _settings.Combat));
            _game.Camera.Snap();
            foreach (var view in _views)
            {
                view.Enter(scene);
            }
        }

        private void Leave()
        {
            _film?.Leave();
            foreach (var view in _views)
            {
                view.Leave();
            }
            _kit.Clear();
        }

        private void End()
        {
            _isHeld = false;
            _film?.Leave();
            _film = null;
            if (_kit == null)
            {
                return;
            }
            // Views only unsubscribe here: everything they created is under the root.
            foreach (var view in _views)
            {
                view.Dispose();
            }
            _views.Clear();
            _game.Camera.Follow(null);
            _kit.Dispose();
            _kit = null;
            Destroy(_root);
        }
    }
}
