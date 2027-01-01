using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Composition root of the station scene: builds the station from its layout, puts the walker in it
    /// and keeps the picture up to date. It only reads the game's state.
    /// </summary>
    public sealed class StationStage : MonoBehaviour, IStationReach
    {
        [Tooltip("Empty = the built-in plan.")]
        [SerializeField] private StationLayout _layout;

        [Tooltip("Empty = the built-in look.")]
        [SerializeField] private StationViewsConfig _config;

        [Tooltip("Novent/Shape Decal: roofs, light, shadows and effects.")]
        [SerializeField] private Shader _shapeShader;

        [Tooltip("Interaction point for the manual Oxygen pump beside the outer airlock door.")]
        [SerializeField] private Transform _oxygenPumpPoint;

        [Tooltip("The pump station without its water, then the glass over it.")]
        [SerializeField] private Texture2D _oxygenPumpPicture;

        [SerializeField] private Texture2D _oxygenPumpGlass;

        [Tooltip("Novent/Painting.")]
        [SerializeField] private Shader _paintingShader;

        private readonly List<RoomSign> _signs = new();
        private readonly List<ResidentView> _residents = new();
        private StationViewsSettings _settings;
        private StationPlan _plan;
        private StationPresence _presence;
        private IRemoteWalkers _remoteWalkers;
        private IWalker _localWalker;
        private StationDoors _doors;
        private IStation _station;
        private IStory _story;
        private ITrade _trade;
        private IStationGuide _guide;
        private IContentDatabase _content;
        private IInteractions _interactions;
        private ICameraRig _camera;
        private ICharacterVisual _body;
        private WalkerView _walker;
        private CrewWalkers _others;
        private Func<Vector2, float> _shareAt;
        private StationCameraTarget _view;
        private StationRoomViews _rooms;
        private OxygenPumpView _pump;
        // The walker's own size (PlayerExtra), so the way never leads where one cannot stand.
        private const float BodyRadius = 0.4f;
        private HatchView _hatch;
        private TrailView _trail;
        private IStationOxygen _oxygen;
        private StationCanvas _canvas;
        private StationLight _light;
        private RoomRelight _relight;
        private bool _isStale;
        private string _enteredRoom;
        private float _cameraSize;
        private float _roomCameraSize;
        private float _roomCameraSeconds;

        private void Awake()
        {
            if (_shapeShader == null)
            {
                Debug.LogError($"{name}: StationStage needs the shader Novent/Shape Decal. Run Novent > Scenes > Rebuild Station.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            _settings = _config != null ? _config.Settings : new StationViewsSettings();
            _plan = new StationPlan(_layout != null ? _layout.Settings : new StationLayoutSettings());
            _station = Services.Get<IStation>();
            _story = Services.Get<IStory>();
            _trade = Services.Get<ITrade>();
            _guide = Services.Get<IStationGuide>();
            _content = Services.Get<IContentDatabase>();
            if (_content.Number("StationMovement", "c1", "DoorInPlace") == 1f)
            {
                _doors = new StationDoors(_plan, _content);
            }
            else
            {
                _roomCameraSize = _content.Number("StationMovement", "c1", "RoomCameraSize");
                _roomCameraSeconds = _content.Number("StationMovement", "c1", "RoomCameraSeconds");
            }
            _interactions = Services.Get<IInteractions>();
            _camera = Services.Get<ICameraRig>();

            var walker = _localWalker = Services.Get<IWalker>();
            Services.TryGet(out _remoteWalkers);
            Services.Register<IStationReach>(this);
            var stationInteractions = _oxygenPumpPoint == null
                ? new StationInteractions(_plan, _station)
                : new StationInteractions(_plan, _station, Services.Get<IStationOxygen>(),
                    Services.Get<IRequestChannel>(), new Vector2(_oxygenPumpPoint.position.x, _oxygenPumpPoint.position.z));
            _presence = new StationPresence(_plan, walker, _interactions, stationInteractions);
            BuildViews(walker);
            _camera.Follow(_view);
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
            EventBus<StationStateChangedEvent>.Subscribe(HandleStationState);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorageChanged);
            EventBus<MilestoneReachedEvent>.Subscribe(HandleMilestoneReached);
            EventBus<StoryChangedEvent>.Subscribe(HandleStoryChanged);
            EventBus<DialogueLineShownEvent>.Subscribe(HandleLineShown);
            EventBus<ResidentTalkedEvent>.Subscribe(HandleResidentTalked);
        }

        private void OnDisable()
        {
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoomRepaired);
            EventBus<StationStateChangedEvent>.Unsubscribe(HandleStationState);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorageChanged);
            EventBus<MilestoneReachedEvent>.Unsubscribe(HandleMilestoneReached);
            EventBus<StoryChangedEvent>.Unsubscribe(HandleStoryChanged);
            EventBus<DialogueLineShownEvent>.Unsubscribe(HandleLineShown);
            EventBus<ResidentTalkedEvent>.Unsubscribe(HandleResidentTalked);
            LeaveStation();
            RimLight.Clear();
        }

        private void OnDestroy()
        {
            if (Services.TryGet<IStationReach>(out var reach) && ReferenceEquals(reach, this))
            {
                Services.Unregister<IStationReach>();
            }
            _canvas?.Dispose();
            _relight?.Dispose();
            _pump?.Dispose();
            _rooms?.Dispose();
            _hatch?.Dispose();
            _trail?.Dispose();
        }

        private void Update()
        {
            _walker.Refresh();
            _others.Refresh(_shareAt ??= place => _rooms.ShareOf(_plan.RoomAt(place) ?? StationLayoutSettings.Hub));
            // Gone to the port or outside: the picture stays until the next scene takes over.
            if (_presence.IsInside)
            {
                Show(_presence.CurrentRoom, Time.deltaTime);
                Frame(_roomCameraSeconds);
            }
            if (_isStale)
            {
                Refresh();
            }
        }

        // After the camera has moved, so the light sheet covers just what is on screen.
        private void LateUpdate()
        {
            var time = Time.time;
            var window = new ViewWindow(_camera.Focus, _camera.HalfView, _settings.WindowMargin);
            _canvas.Begin(window, Time.deltaTime, _settings.Outside);
            _rooms.Draw(_canvas, window, time, Time.deltaTime);
            DrawPump();
            // The walker was placed in Update; someone going through the roof stands higher.
            var height = _hatch?.Refresh() ?? 0f;
            if (height > 0f)
            {
                _body.SetPosition(_walker.Position, height);
            }
            _light.Draw(_canvas, _rooms, window, time, Time.deltaTime, _walker.Position, _presence.IsInside);
            _relight.Draw(_canvas.Glow, time, _canvas.Comfort.IsMotionReduced, _canvas.Comfort.IsFlickerReduced);
            DrawPeople(time);
            _trail?.Refresh(_walker.Position, _presence.IsInside ? GoalOf(_guide.Hint.RoomId) : null, time, Time.deltaTime,
                _canvas.Comfort.IsMotionReduced);
            DrawSigns(window, time);
            _canvas.End(_camera);
        }

        private void BuildViews(IWalker walker)
        {
            var factory = Services.Get<IVisualFactory>();
            var markers = Services.Get<IWorldMarkers>();
            var text = Services.Get<IGameText>();
            var blocks = new StationBlocks(factory, Services.Get<IVisualCatalog>(), _settings);
            _rooms = new StationRoomViews(_plan, blocks, factory, _settings, transform, _doors);
            _relight = new RoomRelight(transform);
            _rooms.Repaired += HandleRoomLitUp;
            if (_oxygenPumpPicture != null && _oxygenPumpGlass != null && _paintingShader != null)
            {
                _oxygen = Services.Get<IStationOxygen>();
                _pump = new OxygenPumpView(transform, _paintingShader, _oxygenPumpPicture, _oxygenPumpGlass);
            }
            if (_paintingShader != null)
            {
                _hatch = new HatchView(Services.Get<IVisualCatalog>(), transform, _paintingShader);
                _trail = new TrailView(Services.Get<IVisualCatalog>(), transform, _paintingShader, _plan.Geometry,
                    BodyRadius);
            }
            foreach (var spot in _plan.Spots)
            {
                _signs.Add(new RoomSign(_plan.Space(spot.RoomId), _plan.WallHeight, markers, text, factory, _settings, transform));
            }
            var settled = Services.Get<StationArrival>().SettledResidents;
            foreach (var resident in _plan.Residents)
            {
                _residents.Add(new ResidentView(resident, settled, factory, Services.Get<IVisualCatalog>(), markers, text, _settings,
                    _plan, transform));
            }
            _body = factory.CreateCharacter(transform, CharacterId(), _settings.CharacterAccent);
            ActorLayer.Lift(_body.Root);
            _walker = new WalkerView(walker, Services.Get<ISimulation>(), _body);
            _others = new CrewWalkers(transform, nameof(GameScene.Station), _settings.CharacterAccent, ActorLayer.Lift);
            _view = new StationCameraTarget(_walker, _camera, _settings);
            _canvas = new StationCanvas(transform, _shapeShader, _content);
            _light = new StationLight(_plan, _content, _settings.Light, _canvas.Vfx);
        }

        private string CharacterId()
        {
            return Services.TryGet<ICharacterChoice>(out var choice) ? choice.LocalCharacterId : _settings.CharacterId;
        }

        private void Enter(StationSpawn spawn)
        {
            _presence.Enter(spawn);
            _walker.Refresh();
            _doors?.Reset();
            Show(_presence.CurrentRoom, 0f);
            Refresh();
            Frame(0f);
            _camera.Snap();
        }

        /// <param name="room">Null = the hub.</param>
        private void Show(string room, float deltaTime)
        {
            TellRoom(room);
            var space = room ?? StationLayoutSettings.Hub;
            _isStale |= space != _rooms.Current;
            _rooms.Step(room, _presence.Position, deltaTime, ViewComfort.Current.IsMotionReduced);
        }

        private void TellRoom(string room)
        {
            if (_enteredRoom != room)
            {
                _enteredRoom = room;
                EventBus<StationRoomEnteredEvent>.Publish(new StationRoomEnteredEvent(room));
            }
        }

        private void LeaveStation()
        {
            _presence?.Leave();
            TellRoom(null);
        }

        private void Frame(float seconds)
        {
            var size = StationCameraTarget.SizeForRoom(_rooms.Current, _doors != null, _settings.CameraSize, _roomCameraSize);
            if (size != _cameraSize)
            {
                _cameraSize = size;
                _camera.SetSize(size, seconds);
            }
        }

        private void Refresh()
        {
            _isStale = false;
            _rooms.Refresh(_station, _story);
            var hintedRoom = _guide.Hint.RoomId;
            var canOpenTrade = _trade.CheckOpen().IsOk;
            for (var i = 0; i < _signs.Count; i++)
            {
                var roomId = _plan.Spots[i].RoomId;
                _signs[i].SetStatus(RoomStatus.Read(roomId, _station, _story, _content, canOpenTrade), roomId == hintedRoom);
            }
            foreach (var resident in _plan.Residents)
            {
                resident.Refresh(_station, _story);
            }
        }

        // Without its painting the room shows the gray block of the pump.
        private void DrawPump()
        {
            if (_pump == null)
            {
                return;
            }

            var tank = _oxygen.OxygenOf(Services.Get<INetSession>().LocalPlayer);
            _pump.Refresh(_rooms.IsPainted ? _rooms.ShareOf(StationRooms.Airlock) : 0f, tank.Amount / tank.Capacity, Time.deltaTime);
        }

        // Where one stands to use the room.
        private Vector2? GoalOf(string roomId)
        {
            foreach (var spot in _plan.Spots)
            {
                if (spot.RoomId == roomId)
                {
                    return spot.Position;
                }
            }
            return null;
        }

        private void DrawPeople(float time)
        {
            _body.SetSeenThrough(_presence.IsInside && _rooms.Hides(_walker.Position));
            var prompts = _interactions.Prompts;
            var talkingTo = prompts.Count > 0 && prompts[0].Kind == InteractionKinds.Talk ? prompts[0].TargetId : null;
            StepResidents(Time.deltaTime);
            foreach (var resident in _residents)
            {
                resident.Draw(_rooms.ShareOf(resident.SpaceId), _walker.Position, time, Time.deltaTime, _canvas.Comfort.IsMotionReduced, talkingTo);
            }
        }

        private void StepResidents(float deltaTime)
        {
            var phase = Services.Get<IDayCycle>().Phase;
            Vector2? player = _presence.IsInside ? _walker.Position : null;
            ResidentRoutine first = null;
            foreach (var resident in _residents)
            {
                var routine = resident.Routine;
                if (routine == null || !resident.IsHere)
                {
                    continue;
                }

                var isGuided = _guide.Hint.RoomId == _plan.RoomOfWork(routine.Id);
                routine.Step(deltaTime, player, phase == DayPhase.Evening, phase == DayPhase.Sleep, isGuided);
                if (first != null)
                {
                    ResidentRoutine.Meet(first, routine);
                }
                first = routine;
            }
        }

        private ResidentRoutine RoutineOf(string id)
        {
            foreach (var resident in _residents)
            {
                if (resident.Routine?.Id == id)
                {
                    return resident.Routine;
                }
            }
            return null;
        }

        private void HandleResidentTalked(ResidentTalkedEvent e)
        {
            RoutineOf(e.SpeakerId)?.Talk(false);
        }

        private void DrawSigns(in ViewWindow window, float time)
        {
            var prompts = _interactions.Prompts;
            Vector2? taken = null;
            // The walker's own room first: the others keep off its name.
            foreach (var sign in _signs)
            {
                if (sign.RoomId == _rooms.Current)
                {
                    DrawSign(sign, window, ref taken, prompts);
                }
            }

            foreach (var sign in _signs)
            {
                if (sign.RoomId != _rooms.Current)
                {
                    DrawSign(sign, window, ref taken, prompts);
                }
            }
        }

        private void DrawSign(RoomSign sign, in ViewWindow window, ref Vector2? taken, IReadOnlyList<InteractionOption> prompts)
        {
            var isHere = sign.RoomId == _rooms.Current;
            var isAtSpot = prompts.Count > 0 && prompts[0].TargetId == sign.RoomId;
            var door = _doors?.PositionOf(sign.RoomId);
            // A screen over the station lets the picture through; names would lie under its words.
            if (Services.TryGet<IGameInput>(out var input) && input.Context != InputContext.Walk)
            {
                sign.Hide();
                return;
            }

            var isNamed = _doors != null ? sign.RoomId == _rooms.NamedRoom || (sign.IsHinted && !isHere) : isHere || sign.IsHinted;
            // The prompt says where one is and hangs in the same place.
            sign.Refresh(window, ref taken, isHere, isNamed && !isAtSpot, door, _rooms.RoofHeightOf(sign.RoomId));
        }

        private void HandleRoomLitUp(string roomId)
        {
            foreach (var spot in _plan.Spots)
            {
                if (spot.RoomId == roomId)
                {
                    RepairWave.EmitMachine(_canvas.Vfx, roomId, spot.Position);
                    _relight.Start(_plan.Space(roomId).Rim.Points,
                        RepairWave.Center(_plan.Space(StationLayoutSettings.Hub).Rim.Points), Time.time);
                    return;
                }
            }
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            // Everyone wakes up where they went to sleep.
            if (_presence != null && _presence.IsInside)
            {
                Enter(StationSpawn.Bed);
            }
        }

        // People who are not in this room, or not in the station at all, speak over the radio.
        private void HandleLineShown(DialogueLineShownEvent e)
        {
            Vector2? speaker = null;
            foreach (var resident in _plan != null ? _plan.Residents : Array.Empty<StationResident>())
            {
                if (resident.Plan.Id == e.SpeakerId && _rooms != null && resident.IsHere
                    && resident.SpaceId == _rooms.Current)
                {
                    speaker = resident.Position;
                }
            }
            if (e.LineId == null)
            {
                foreach (var view in _residents)
                {
                    view.Routine?.EndTalk();
                }
            }
            else
            {
                RoutineOf(e.SpeakerId)?.Talk(true);
            }
            var isLocalSpeaker = e.LineId != null && string.Equals(e.SpeakerId, CharacterId(), StringComparison.OrdinalIgnoreCase);
            _view?.Listen(speaker, isLocalSpeaker);
        }

        private void HandlePhaseChanged(DayPhaseChangedEvent e)
        {
            _isStale = _presence != null;
        }

        // The trade and trip rules move the walker on themselves; the station only has to let go first.
        private void HandleTradeStarted(TradeStartedEvent e)
        {
            LeaveStation();
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            LeaveStation();
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            _rooms?.Forget();
            _isStale = _presence != null;
        }

        public bool IsInReach(PlayerId player, string roomId)
        {
            if (player == _localWalker.Owner)
            {
                return true;
            }
            if (!isActiveAndEnabled || _remoteWalkers == null)
            {
                return false;
            }
            foreach (var walker in _remoteWalkers.All)
            {
                if (walker.Owner != player || !walker.IsActive
                    || walker.Place != nameof(GameScene.Station))
                {
                    continue;
                }
                if (roomId == null || _plan.RoomAt(walker.ReportedPosition) == roomId)
                {
                    return true;
                }
                foreach (var spot in _plan.Spots)
                {
                    if (spot.RoomId == roomId
                        && (spot.Position - walker.ReportedPosition).sqrMagnitude <= _plan.InteractRange * _plan.InteractRange)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void HandleStationState(StationStateChangedEvent e) => _isStale = _presence != null;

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
