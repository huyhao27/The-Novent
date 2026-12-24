using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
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

        [Tooltip("Empty = the built-in look.")]
        [SerializeField] private PortViewsConfig _config;

        private PortViewsSettings _settings;
        private ITrade _trade;
        private INetSession _net;
        private IWalker _body;
        private IInteractions _interactions;
        private WalkerView _walker;
        private FabricatorView _fabricator;
        private CareView _care;
        private CounterView _counter;
        private QueueView _queue;
        private DockView[] _docks;
        private GoodsView _hand;
        private IShapeDecal _ring;

        private void Start()
        {
            _settings = _config != null ? _config.Settings : new PortViewsSettings();
            _trade = Services.Get<ITrade>();
            _net = Services.Get<INetSession>();
            _body = Services.Get<IWalker>();
            _interactions = Services.Get<IInteractions>();
            BuildViews();

            var camera = Services.Get<ICameraRig>();
            camera.SetSize(_settings.CameraSize);
            camera.Follow(new FixedTarget(_trade.Layout.Floor.center + _settings.CameraShift));
            camera.Snap();
        }

        private void Update()
        {
            _walker.Refresh();
            ShowRing();
            var session = _trade.Session;
            if (session == null)
            {
                // Closed: the picture stays as it was until the station scene takes over.
                return;
            }
            _fabricator.Refresh(session);
            _care.Refresh(session);
            _counter.Refresh(session);
            _queue.Refresh(session);
            for (var i = 0; i < _docks.Length && i < session.Docks.Count; i++)
            {
                _docks[i].Refresh(session, session.Docks[i]);
            }
            ShowHand(session);
        }

        private void BuildViews()
        {
            var factory = Services.Get<IVisualFactory>();
            var texts = Services.Get<IGameText>();
            var content = Services.Get<IContentDatabase>();
            var layout = _trade.Layout;
            var kit = new PortKit(factory, Services.Get<IWorldMarkers>(), texts, _settings, transform);

            PortRoomView.Build(kit, layout);
            _fabricator = new FabricatorView(kit, layout);
            _care = new CareView(kit, layout, content.Number("Waste", "c1", "WarningThreshold"));
            _counter = new CounterView(kit, layout);
            _queue = new QueueView(kit, layout);
            _docks = new DockView[layout.DockCount];
            var goodbye = Goodbye(content.Dialogue, texts);
            for (var i = 0; i < _docks.Length; i++)
            {
                _docks[i] = new DockView(kit, layout, i, goodbye);
            }
            _walker = new WalkerView(_body, Services.Get<ISimulation>(),
                factory.CreateCharacter(transform, CharacterId(), _settings.CharacterAccent));
            _hand = new GoodsView(kit);
            _ring = factory.CreateDecal(transform);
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
            _hand.Sprite.SetPosition(_walker.Position + _walker.Facing * _settings.HandOffset.x, _settings.HandOffset.y);
        }

        private void ShowRing()
        {
            var prompts = _interactions.Prompts;
            if (!_body.IsActive || prompts.Count == 0)
            {
                _ring.Hide();
                return;
            }
            var radius = _settings.PromptRingRadius + _settings.PromptPulse.x * Mathf.Sin(Time.time * _settings.PromptPulse.y);
            _ring.ShowRing(prompts[0].Position, radius, _settings.PromptRingWidth, _settings.Prompt);
        }
    }
}
