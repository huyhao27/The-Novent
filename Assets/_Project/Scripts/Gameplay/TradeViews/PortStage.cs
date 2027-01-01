using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// Composition root of the port scene: draws the open trading session. The trade rules put the walker
    /// in the room and offer its prompts, so this only reads.
    /// </summary>
    public sealed class PortStage : MonoBehaviour
    {
        private const string GoodbyeScene = "C1.8-bubble";
        private const int VipSpeechLineLength = 42;

        [Tooltip("Empty = the built-in look.")]
        [SerializeField] private PortViewsConfig _config;

        [Tooltip("Novent/Shape Decal: sky, light, shadows and effects.")]
        [SerializeField] private Shader _shapeShader;

        [Tooltip("Port plane position of the VIP's speech label, in world units.")]
        [SerializeField] private Vector2 _vipSpeechPlace = new(3.8f, -3f);

        private PortViewsSettings _settings;
        private ITrade _trade;
        private INetSession _net;
        private IWalker _body;
        private PortMark _aim;
        private ShipDamageView[] _damages;
        private PortMark[] _jammed;
        private IInteractions _interactions;
        private WalkerView _walker;
        private CrewWalkers _others;
        private FabricatorView _fabricator;
        private CareView _care;
        private CounterView _counter;
        private QueueView _queue;
        private DockView[] _docks;
        private GoodsView _hand;
        private PortKit _kit;
        private readonly Dictionary<PlayerId, GoodsView> _crewHands = new();
        private readonly List<PlayerId> _gone = new();
        private readonly Stack<GoodsView> _spareHands = new();
        private DockWatch[] _watches;
        private ICameraRig _camera;
        private PortCanvas _canvas;
        private PortLight _light;
        private PortPainting _painting;
        private ServiceMarks _marks;
        private IVipTrade _vip;
        private IWorldLabel _vipSpeech;
        private VipShipView _vipShip;
        private IGameText _texts;
        private string _shownVipLine;

        private void Awake()
        {
            if (_shapeShader == null)
            {
                Debug.LogError($"{name}: PortStage needs the shader Novent/Shape Decal. Run Novent > Scenes > Rebuild Port.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            _settings = _config != null ? _config.Settings : new PortViewsSettings();
            _trade = Services.Get<ITrade>();
            _net = Services.Get<INetSession>();
            _body = Services.Get<IWalker>();
            _interactions = Services.Get<IInteractions>();
            Services.TryGet(out _vip);
            BuildViews();

            _camera = Services.Get<ICameraRig>();
            _camera.SetSize(_settings.CameraSize);
            _camera.Follow(new FixedTarget(_trade.Layout.Floor.center + _settings.CameraShift));
            _camera.Snap();
        }

        private void OnDisable()
        {
            RimLight.Clear();
        }

        private void OnDestroy()
        {
            _canvas?.Dispose();
            _aim?.Dispose();
            foreach (var damage in _damages ?? Array.Empty<ShipDamageView>())
            {
                damage.Dispose();
            }
            foreach (var mark in _jammed ?? Array.Empty<PortMark>())
            {
                mark.Dispose();
            }
            _painting?.Dispose();
        }

        private void Update()
        {
            _walker.Refresh();
            _others.Refresh();
            var session = _trade.Session;
            RefreshVipSpeech();
            _vipShip.Refresh();
            if (session == null)
            {
                // Closed: the picture stays as it was until the station scene takes over.
                return;
            }
            _fabricator.Refresh(session);
            _care.Refresh(session);
            _counter.Refresh(session);
            _queue.Refresh(session);
            _light.Refresh(session);
            for (var i = 0; i < _docks.Length && i < session.Docks.Count; i++)
            {
                var ship = session.Docks[i].Ship;
                _docks[i].Refresh(session, session.Docks[i], _canvas.Comfort.IsMotionReduced);
                DockEffects.Emit(_canvas.Vfx, _watches[i].Read(ship, Time.time), _docks[i].ShipPlace, _docks[i].Outward);
            }
            ShowHand(session);
        }

        // After the camera has moved, so the light sheet covers just what is on screen.
        private void LateUpdate()
        {
            var time = Time.time;
            var window = new ViewWindow(_camera.Focus, _camera.HalfView, _settings.WindowMargin);
            _canvas.Begin(Time.deltaTime);
            PortSky.Draw(_canvas.Back, window, _canvas.Comfort.IsMotionReduced ? 0f : time, _settings);
            _painting?.Draw(_canvas, _trade.Session, window, time);
            DrawDocks(_trade.Session);
            _counter.Draw(_canvas.UnderActors);
            _light.Draw(_canvas, window, time, Time.deltaTime, _walker.Position, _body.IsActive);
            DrawRing(time);
            _canvas.End(_camera);
        }

        private void BuildViews()
        {
            var factory = Services.Get<IVisualFactory>();
            var texts = Services.Get<IGameText>();
            _texts = texts;
            var content = Services.Get<IContentDatabase>();
            var layout = _trade.Layout;
            // A room made by hand wins over the painting.
            _painting = _settings.RoomPrefab == null ? PortPainting.Open(layout, _settings, transform) : null;
            var kit = new PortKit(factory, Services.Get<IWorldMarkers>(), texts, _settings, transform, _painting != null);
            _vipSpeech = kit.CreateLabel(_vipSpeechPlace, _settings.SpeechHeight, hasPlate: true);
            _vipSpeech.SetVisible(false);
            _vipShip = new VipShipView(kit, layout, _vip);

            PortRoomView.Build(kit, layout);
            _fabricator = new FabricatorView(kit, layout);
            _care = new CareView(kit, layout, content.Number("Waste", "c1", "WarningThreshold"));
            _counter = new CounterView(kit, layout);
            _queue = new QueueView(kit, layout);
            _docks = new DockView[layout.DockCount];
            _watches = new DockWatch[layout.DockCount];
            var goodbye = Goodbye(content.Dialogue, texts);
            var hasInterpreter = Services.TryGet<IStory>(out var story) && story.HasReached(GameIds.MilestoneLinh);
            var catalog = Services.Get<IVisualCatalog>();
            _aim = new PortMark("UI_Aim_Orange", catalog, transform);
            _jammed = new PortMark[layout.DockCount];
            _damages = new ShipDamageView[layout.DockCount];
            for (var i = 0; i < _docks.Length; i++)
            {
                _jammed[i] = new PortMark("UI_Aim_Blocked", catalog, transform);
                _damages[i] = new ShipDamageView(catalog, transform);
                _docks[i] = new DockView(kit, layout, i, goodbye, hasInterpreter, _jammed[i], _damages[i]);
                _watches[i] = new DockWatch(_settings.RetroSeconds);
            }
            var body = factory.CreateCharacter(transform, CharacterId(), _settings.CharacterAccent);
            BrightSprite.Lift(body.Root);
            _walker = new WalkerView(_body, Services.Get<ISimulation>(), body);
            _others = new CrewWalkers(transform, nameof(GameScene.Port), _settings.CharacterAccent, BrightSprite.Lift);
            _kit = kit;
            _hand = new GoodsView(kit);
            _canvas = new PortCanvas(transform, _shapeShader, content);
            _light = new PortLight(layout, content, _settings, _canvas.Vfx, _painting);
            _marks = new ServiceMarks(_settings, layout);
        }

        private void RefreshVipSpeech()
        {
            var lineId = _vip?.VisitLineId;
            if (lineId == _shownVipLine)
            {
                return;
            }
            _shownVipLine = lineId;
            if (lineId != null)
            {
                var speaker = _vip.VisitingGuestId == VipOrder.Elonko ? "speaker.elonko" : "speaker.trumbo";
                var speech = _texts.Get("line." + lineId);
                if (speech.Length > VipSpeechLineLength)
                {
                    var wrap = speech.LastIndexOf(' ', speech.Length / 2);
                    if (wrap > 0)
                    {
                        speech = speech.Substring(0, wrap) + "\n" + speech.Substring(wrap + 1);
                    }
                }
                _vipSpeech.SetText(_texts.Get(speaker) + "\n" + speech);
            }
            _vipSpeech.SetVisible(lineId != null);
        }

        private string CharacterId()
        {
            return Services.TryGet<ICharacterChoice>(out var choice) ? choice.LocalCharacterId : _settings.CharacterId;
        }

        private static string Goodbye(IReadOnlyList<DialogueLineDef> lines, IGameText texts)
        {
            foreach (var line in lines)
            {
                if (line.SceneId == GoodbyeScene)
                {
                    return texts.Get("line." + line.LineId);
                }
            }
            return null;
        }

        private void ShowHand(ITradeSession session)
        {
            _hand.Show(_body.IsActive ? session.Hand(_net.LocalPlayer) : null);
            PlaceHand(_hand, _walker);
            foreach (var player in _net.Players)
            {
                var key = session.Hand(player);
                if (player == _net.LocalPlayer || key == null || !_others.TryGetView(player, out var view))
                {
                    continue;
                }
                if (!_crewHands.TryGetValue(player, out var hand))
                {
                    hand = _spareHands.Count > 0 ? _spareHands.Pop() : new GoodsView(_kit);
                    _crewHands.Add(player, hand);
                }
                hand.Show(key);
                PlaceHand(hand, view);
            }

            _gone.Clear();
            foreach (var pair in _crewHands)
            {
                if (session.Hand(pair.Key) == null || !_others.TryGetView(pair.Key, out _))
                {
                    pair.Value.Show(null);
                    _spareHands.Push(pair.Value);
                    _gone.Add(pair.Key);
                }
            }
            foreach (var player in _gone)
            {
                _crewHands.Remove(player);
            }
        }

        private void PlaceHand(GoodsView hand, WalkerView view)
        {
            hand.Sprite.SetPosition(view.Position + view.Facing * _settings.HandOffset.x, _settings.HandOffset.y);
        }

        private void DrawDocks(ITradeSession session)
        {
            if (session == null)
            {
                return;
            }
            var player = _body.IsActive ? _walker.Position : (Vector2?)null;
            for (var i = 0; i < _docks.Length && i < session.Docks.Count; i++)
            {
                var dock = session.Docks[i];
                _docks[i].DrawSpot(_canvas.UnderActors, dock, PortMark.Pulse(Time.time, _canvas.Comfort.IsMotionReduced));
                _marks.Draw(_canvas.Top, dock, _docks[i].ShipPlace, player, _interactions);
                if (dock.Ship != null)
                {
                    _light.AddShip(_docks[i].ShipPlace);
                }
            }
        }

        private bool IsJammedDock(Vector2 place)
        {
            var session = _trade.Session;
            for (var i = 0; session != null && i < _docks.Length && i < session.Docks.Count; i++)
            {
                if (_docks[i].IsJammedAt(session.Docks[i], place))
                {
                    return true;
                }
            }
            return false;
        }

        private void DrawRing(float time)
        {
            var prompts = _interactions.Prompts;
            var isShown = _body.IsActive && prompts.Count > 0 && !IsJammedDock(prompts[0].Position);
            if (_aim.Draw(isShown, isShown ? prompts[0].Position : default, PortMark.Pulse(time, _canvas.Comfort.IsMotionReduced))
                || !isShown)
            {
                return;
            }
            var pulse = _canvas.Comfort.IsMotionReduced ? 0f : _settings.PromptPulse.x * Mathf.Sin(time * _settings.PromptPulse.y);
            _canvas.Top.AddGroundRing(prompts[0].Position, _settings.PromptRingRadius + pulse, _settings.PromptRingWidth, _settings.Prompt);
        }
    }
}
