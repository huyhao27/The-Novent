using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Tests.Gameplay.Content;
using Novent.Tests.Gameplay.Gear.Fakes;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    /// <summary>The gear module on a running trip with the shipped tables, a flyer at the origin aiming along +x.</summary>
    public sealed class GearRig : IDisposable
    {
        public const float DeltaTime = 0.02f;
        public static readonly ContentDatabase Content = new(ProjectContent.Read("Tables", "*.csv"));
        private static readonly Vector2 s_ahead = new(20f, 0f);

        private readonly List<MapNode> _nodes = new();

        public GearRig(Action<FakeEquipment> setUp = null, INetSession session = null,
            Func<Vector2, bool> isOnScreen = null, int departureCrewCount = 1, ContentDatabase content = null)
        {
            EventBusRegistry.ClearAll();
            Session = session ?? new OfflineSession(1);
            Requests = new RequestChannel(() => Session.LocalPlayer);
            Creatures = new FakeCreatures(Requests);
            Requests.Register<DamageNodeRequest>((_, request) => NodeHits.Add(request));
            Requests.Register<TakeNodeRequest>((sender, request) => TakeNode(sender, request.NodeId));
            EventBus<NoticePostedEvent>.Subscribe(e => Notices.Add(e.Text.ToString()));
            EventBus<ToolFiredEvent>.Subscribe(Shots.Add);
            EventBus<LootCollectedEvent>.Subscribe(Collected.Add);
            EventBus<CreatureEscapedEvent>.Subscribe(Escapes.Add);
            EventBus<CreatureResistedEvent>.Subscribe(Resisted.Add);

            setUp?.Invoke(Equipment);
            Flyers.Local = Flyer;
            Flyers.List.Add(Flyer);
            Gear = new GearSystem(
                content ?? Content, Requests, Equipment, Commands, () => Session, () => Flyers, () => Creatures, new GearSettings(),
                isOnScreen);
            Scene = new MapScene { Id = SceneIds.Belt, Geometry = Geometry, Nodes = _nodes };
            Gear.BeginTrip(new TripContext(1, 1, default(DayPhase), departureCrewCount));
            Gear.EnterScene(Scene);
        }

        public INetSession Session { get; }
        public RequestChannel Requests { get; }
        public FakeCreatures Creatures { get; }
        public FakeEquipment Equipment { get; } = new();
        public FakeCommands Commands { get; } = new();
        public FakeFlyer Flyer { get; } = new();
        public FakeFlyers Flyers { get; } = new();
        public FakeGeometry Geometry { get; } = new();
        public MapScene Scene { get; }
        public GearSystem Gear { get; }
        public List<DamageNodeRequest> NodeHits { get; } = new();
        public List<string> Notices { get; } = new();
        public List<ToolFiredEvent> Shots { get; } = new();
        public List<LootCollectedEvent> Collected { get; } = new();
        public List<CreatureEscapedEvent> Escapes { get; } = new();
        public List<CreatureResistedEvent> Resisted { get; } = new();

        public void Dispose()
        {
            Gear.Dispose();
            EventBusRegistry.ClearAll();
        }

        public FakeCreature AddCreature(string speciesId, float hp, float maxHp, float x = 5f, string id = "c")
        {
            return Creatures.Add(new FakeCreature(id, speciesId, new Vector2(x, 0f), hp, maxHp));
        }

        public MapNode AddNode(string definitionId, Vector2 position, params ItemAmount[] loot)
        {
            var definition = Content.ResourceNodes.Get(definitionId);
            var node = new MapNode("node:" + _nodes.Count, definition, position, definition.MaxDurability, loot);
            _nodes.Add(node);
            return node;
        }

        public void TakeNode(PlayerId player, string nodeId)
        {
            var node = _nodes.Find(candidate => candidate.Id == nodeId);
            node.IsDone = true;
            EventBus<NodeTakenEvent>.Publish(new NodeTakenEvent(player, node));
        }

        public void Step(PlayerCommand command, int count = 1)
        {
            for (var i = 0; i < count; i++)
            {
                Commands.Current = command;
                Gear.Step(DeltaTime);
            }
        }

        public void Press(int count = 1)
        {
            Step(Aimed(isPressed: true, isHeld: true), count);
        }

        public void Hold(int count = 1)
        {
            Step(Aimed(isPressed: false, isHeld: true), count);
        }

        public void Idle(int count = 1)
        {
            Step(Aimed(isPressed: false, isHeld: false), count);
        }

        public void HoldAt(Vector2 point, int count = 1)
        {
            Step(new PlayerCommand { IsAiming = true, AimPoint = point, FireHeld = true }, count);
        }

        public void SelectSlot(int slot)
        {
            Step(new PlayerCommand { Slot = slot });
        }

        private static PlayerCommand Aimed(bool isPressed, bool isHeld)
        {
            return new PlayerCommand { IsAiming = true, AimPoint = s_ahead, FirePressed = isPressed, FireHeld = isHeld };
        }
    }
}
