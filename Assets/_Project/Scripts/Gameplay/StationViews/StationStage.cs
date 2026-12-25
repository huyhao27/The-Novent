using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Composition root of the station scene: builds the station from its layout, puts the walker in it
    /// and keeps the picture up to date. It only reads the game's state.
    /// </summary>
    public sealed class StationStage : MonoBehaviour
    {
        [Tooltip("Empty = the built-in plan.")]
        [SerializeField] private StationLayout _layout;

        [Tooltip("Empty = the built-in look.")]
        [SerializeField] private StationViewsConfig _config;

        private readonly List<SpaceView> _spaces = new();
        private readonly List<RoomSign> _signs = new();
        private readonly List<ResidentView> _residents = new();
        private StationViewsSettings _settings;
        private StationPlan _plan;
        private StationPresence _presence;
        private IStation _station;
        private IStory _story;
        private IStationGuide _guide;
        private IContentDatabase _content;
        private IInteractions _interactions;
        private ICameraRig _camera;
        private WalkerView _walker;
        private ScreenTint _tint;
        private IShapeDecal _ring;
        private bool _isStale;
        private float _cameraSize;
        private float _roomCameraSize;
        private float _roomCameraSeconds;

        private void Start()
        {
            _settings = _config != null ? _config.Settings : new StationViewsSettings();
            _plan = new StationPlan(_layout != null ? _layout.Settings : new StationLayoutSettings());
            _station = Services.Get<IStation>();
            _story = Services.Get<IStory>();
            _guide = Services.Get<IStationGuide>();
            _content = Services.Get<IContentDatabase>();
            _roomCameraSize = _content.Number("StationMovement", "c1", "RoomCameraSize");
            _roomCameraSeconds = _content.Number("StationMovement", "c1", "RoomCameraSeconds");
            _interactions = Services.Get<IInteractions>();
            _camera = Services.Get<ICameraRig>();

            var walker = Services.Get<IWalker>();
            _presence = new StationPresence(_plan, walker, _interactions, new StationInteractions(_plan, _station));
            BuildViews(walker);
            Refresh();
            _tint.Show(_settings.TintOf(Services.Get<IDayCycle>().Phase));
            _camera.Follow(_walker);
            Enter(Services.Get<StationArrival>().Next);
        }

        private void OnEnable()
        {
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoomRepaired);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorageChanged);
            EventBus<MilestoneReachedEvent>.Subscribe(HandleMilestoneReached);
            EventBus<StoryChangedEvent>.Subscribe(HandleStoryChanged);
        }

        private void OnDisable()
        {
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoomRepaired);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorageChanged);
            EventBus<MilestoneReachedEvent>.Unsubscribe(HandleMilestoneReached);
            EventBus<StoryChangedEvent>.Unsubscribe(HandleStoryChanged);
            _presence?.Leave();
        }

        private void Update()
        {
            if (_isStale)
            {
                Refresh();
            }
            _walker.Refresh();
            var time = Time.time;
            var room = _presence.IsInside ? _plan.RoomAt(_walker.Position) : null;
            Frame(room, _roomCameraSeconds);
            foreach (var space in _spaces)
            {
                space.Refresh(time);
            }
            for (var i = 0; i < _signs.Count; i++)
            {
                _signs[i].Refresh(time, _plan.Spots[i].RoomId == room);
            }
            ShowRing(time);
        }

        private void LateUpdate()
        {
            _tint.Refresh(_camera);
        }

        private void BuildViews(IWalker walker)
        {
            var factory = Services.Get<IVisualFactory>();
            var markers = Services.Get<IWorldMarkers>();
            var text = Services.Get<IGameText>();
            var blocks = new StationBlocks(factory, Services.Get<IVisualCatalog>(), _settings);
            foreach (var space in _plan.Spaces)
            {
                _spaces.Add(new SpaceView(space, SpotOf(space.Id), blocks, factory, _settings, transform));
            }
            foreach (var spot in _plan.Spots)
            {
                _signs.Add(new RoomSign(_plan.Space(spot.RoomId), markers, text, _settings, transform));
            }
            foreach (var resident in _plan.Residents)
            {
                _residents.Add(new ResidentView(resident, _plan, factory, markers, text, _settings, transform));
            }
            _walker = new WalkerView(walker, Services.Get<ISimulation>(),
                factory.CreateCharacter(transform, CharacterId(), _settings.CharacterAccent));
            _ring = factory.CreateDecal(transform);
            _tint = new ScreenTint(transform);
        }

        private string CharacterId()
        {
            return Services.TryGet<ICharacterChoice>(out var choice) ? choice.LocalCharacterId : _settings.CharacterId;
        }

        private StationSpot? SpotOf(string spaceId)
        {
            foreach (var spot in _plan.Spots)
            {
                if (spot.RoomId == spaceId)
                {
                    return spot;
                }
            }
            return null;
        }

        private void Enter(StationSpawn spawn)
        {
            _presence.Enter(spawn);
            _walker.Refresh();
            Frame(_plan.RoomAt(_walker.Position), 0f);
            _camera.Snap();
        }

        // Closer inside a small room; the hub and the port hall keep the wide view.
        private void Frame(string room, float seconds)
        {
            var size = room != null && room != GameIds.RoomPort
                ? _roomCameraSize
                : _settings.CameraSize;
            if (size != _cameraSize)
            {
                _cameraSize = size;
                _camera.SetSize(size, seconds);
            }
        }

        private void Refresh()
        {
            _isStale = false;
            foreach (var space in _spaces)
            {
                space.Show(_station.IsWorking(space.Id));
            }
            var hintedRoom = _guide.Hint.RoomId;
            for (var i = 0; i < _signs.Count; i++)
            {
                var roomId = _plan.Spots[i].RoomId;
                _signs[i].SetStatus(RoomStatus.Read(roomId, _station, _story, _content), roomId == hintedRoom);
            }
            foreach (var resident in _residents)
            {
                resident.Refresh(_story);
            }
        }

        private void ShowRing(float time)
        {
            var prompts = _interactions.Prompts;
            if (!_presence.IsInside || prompts.Count == 0)
            {
                _ring.Hide();
                return;
            }
            var radius = _settings.SpotRadius + _settings.SpotPulse.x * Mathf.Sin(time * _settings.SpotPulse.y);
            _ring.ShowRing(prompts[0].Position, radius, _settings.SpotRingWidth, _settings.SpotColor);
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            // Everyone wakes up where they went to sleep.
            if (_presence != null && _presence.IsInside)
            {
                Enter(StationSpawn.Bed);
            }
        }

        private void HandlePhaseChanged(DayPhaseChangedEvent e)
        {
            _tint?.Show(_settings.TintOf(e.Phase));
            _isStale = _presence != null;
        }

        // The trade and trip rules move the walker on themselves; the station only has to let go first.
        private void HandleTradeStarted(TradeStartedEvent e)
        {
            _presence?.Leave();
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _presence?.Leave();
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            _isStale = _presence != null;
        }

        private void HandleRoomRepaired(RoomRepairedEvent e)
        {
            _isStale = _presence != null;
        }

        private void HandleStorageChanged(StorageChangedEvent e)
        {
            _isStale = _presence != null;
        }

        private void HandleMilestoneReached(MilestoneReachedEvent e)
        {
            _isStale = _presence != null;
        }

        private void HandleStoryChanged(StoryChangedEvent e)
        {
            _isStale = _presence != null;
        }
    }
}
