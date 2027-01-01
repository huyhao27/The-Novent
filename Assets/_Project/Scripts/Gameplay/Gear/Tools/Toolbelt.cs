using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>The local player's four slots on one trip.</summary>
    public sealed class Toolbelt : IToolbelt
    {
        public const int SlotCount = 4;

        private readonly ToolContext _context;
        private readonly ToolRegistry _registry;
        private readonly string[] _slots = new string[SlotCount];
        private readonly ITool[] _tools = new ITool[SlotCount];

        private ITool _hoverTool;
        private float _hoverHp;
        private CreatureMood _hoverMood;
        private bool _wasHoverTargetable;
        private string _containerId;
        private Verdict _containerVerdict;

        public Toolbelt(ToolContext context, ToolRegistry registry, IReadOnlyList<string> loadout)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            HoverVerdict = Verdict.Ok;
            SetLoadout(loadout);
        }

        public IReadOnlyList<string> Slots => _slots;
        public int ActiveIndex { get; private set; }
        public string ActiveToolId => _slots[ActiveIndex];
        public Vector2 Aim => _context.Aim;
        public float Range => _tools[ActiveIndex]?.Range ?? 0f;
        public float CooldownRatio => _tools[ActiveIndex]?.CooldownRatio ?? 0f;
        public int Ammo => _tools[ActiveIndex]?.Ammo ?? 0;
        public int AmmoCapacity => _tools[ActiveIndex]?.AmmoCapacity ?? 0;
        public string BeamTargetId => Beam.TargetId;
        public bool IsBeamActive => Beam.IsActive;
        public float CaptureProgress => Beam.Progress;
        public float BeamGrace => Beam.Grace;
        public bool IsBeamSlipping => Beam.IsSlipping;
        public string HoverTargetId { get; private set; }
        public Verdict HoverVerdict { get; private set; }

        // A holstered Tether may still hold on for its grace period, so look past the active slot.
        private ToolBeam Beam
        {
            get
            {
                for (var i = 0; i < SlotCount; i++)
                {
                    if (_tools[i] != null && _tools[i].Beam.IsActive)
                    {
                        return _tools[i].Beam;
                    }
                }
                return ToolBeam.None;
            }
        }

        /// <summary>Applies owned levels and slots. Tools that stay keep their ammo, cooldown and beam.</summary>
        public void SetLoadout(IReadOnlyList<string> loadout)
        {
            for (var i = 0; i < SlotCount; i++)
            {
                var id = i == 0 ? GameIds.PlasmaTether : loadout != null && i < loadout.Count ? loadout[i] : null;
                if (string.IsNullOrEmpty(id))
                {
                    id = null;
                }
                if (id == _slots[i])
                {
                    _tools[i]?.Refresh();
                    continue;
                }
                _tools[i]?.Release();
                _slots[i] = id;
                _tools[i] = id == null ? null : _registry.Create(id, _context);
            }
            if (_slots[ActiveIndex] == null)
            {
                ActiveIndex = 0;
            }
            _hoverTool = null;
            _containerId = null;
        }

        public void EnterScene(MapScene scene, Vector2? practiceSpot = null)
        {
            Release();
            _context.Scene = scene;
            _context.PracticeSpot = practiceSpot;
        }

        public void Release()
        {
            for (var i = 0; i < SlotCount; i++)
            {
                _tools[i]?.Release();
            }
            Guide = default;
            HoverTargetId = null;
            HoverVerdict = Verdict.Ok;
        }

        public void HandleHit(in FlyerHit hit)
        {
            for (var i = 0; i < SlotCount; i++)
            {
                _tools[i]?.HandleHit(hit);
            }
        }

        public void Step(IFlyer flyer, in PlayerCommand command, float deltaTime)
        {
            var toolCommand = flyer.UsesHostOxygen && (flyer.IsSuffocating || !flyer.IsOutside)
                ? default : command;
            _context.BeginStep(flyer, toolCommand, deltaTime);
            SelectSlot(toolCommand);

            var isStunned = !flyer.CanInteract;
            var canFire = !isStunned && flyer.State != FlyerState.Stunned;
            for (var i = 0; i < SlotCount; i++)
            {
                _tools[i]?.Step(new ToolStep(toolCommand, deltaTime, i == ActiveIndex, canFire, isStunned));
            }
            UpdateHover(toolCommand);
            Guide = canFire && toolCommand.IsAiming && !IsBeamActive && _tools[ActiveIndex] is Gun gun
                ? BuildGuide(gun, toolCommand.StickAimOffset != Vector2.zero) : default;
        }

        /// <summary>A reinforced container only asks that the right tool is on the belt, not in the hand.</summary>
        public Verdict CheckContainer(MapNode container)
        {
            if (_containerId == container.Id)
            {
                return _containerVerdict;
            }
            _containerId = container.Id;
            _containerVerdict = FindContainerVerdict(container);
            return _containerVerdict;
        }

        private Verdict FindContainerVerdict(MapNode container)
        {
            if (string.IsNullOrEmpty(container.Definition.RequiredToolTag))
            {
                return Verdict.Ok;
            }
            for (var i = 0; i < SlotCount; i++)
            {
                if (_tools[i] != null && _tools[i].Check(container).IsOk)
                {
                    return Verdict.Ok;
                }
            }
            return MiningRules.NeedRightTool(_context.Content, container.Definition);
        }

        private void SelectSlot(in PlayerCommand command)
        {
            if (command.Slot >= 1 && command.Slot <= SlotCount)
            {
                if (_slots[command.Slot - 1] != null)
                {
                    ActiveIndex = command.Slot - 1;
                    return;
                }
            }
            if (command.SlotStep == 0)
            {
                return;
            }
            var direction = Math.Sign(command.SlotStep);
            for (var i = 1; i < SlotCount; i++)
            {
                var index = (ActiveIndex + direction * i + SlotCount * 2) % SlotCount;
                if (_slots[index] != null)
                {
                    ActiveIndex = index;
                    return;
                }
            }
        }

        public AimGuide Guide { get; private set; }

        public bool HasDrillBitten => ActiveToolId == GameIds.MiningDrill
            && _tools[ActiveIndex] is MiningTool { HasBitten: true };

        public bool IsMiningToolSelected => _tools[ActiveIndex] is MiningTool;

        public Vector2 AssistStickAim(Vector2 origin, Vector2 direction)
        {
            return StickAimAssist.Of(_context, _tools[ActiveIndex], origin, direction);
        }

        private AimGuide BuildGuide(Gun gun, bool isStick)
        {
            const float farRange = 30f; // Web 164: look farther only for the out-of-range marker.
            var origin = _context.Origin;
            var direction = _context.Aim;
            if (gun.Ammo == 0)
            {
                return isStick ? new AimGuide(AimGuideKind.Empty, origin, direction, gun.Range, true) : default;
            }

            var hit = gun.FindTarget(gun.Range, out var hitDistance, out var isPracticeHit);
            if (hit != null || isPracticeHit)
            {
                return TargetGuide(AimGuideKind.Hit, hit, hitDistance, isStick);
            }
            if (!isStick)
            {
                return default;
            }

            var wall = _context.Scene.Geometry.RayDistance(origin, direction, gun.Range);
            if (wall < gun.Range)
            {
                return new AimGuide(AimGuideKind.Blocked, origin, direction, wall, true);
            }
            hit = gun.FindTarget(farRange, out hitDistance, out isPracticeHit);
            return hit != null || isPracticeHit
                ? TargetGuide(AimGuideKind.OutOfRange, hit, hitDistance, true, gun.Range)
                : new AimGuide(AimGuideKind.Miss, origin, direction, gun.Range, true);
        }

        private AimGuide TargetGuide(AimGuideKind kind, ICreature hit, float hitDistance, bool isStick, float length = 0f)
        {
            var origin = _context.Origin;
            var direction = _context.Aim;
            var radius = hit?.HitRadius ?? PracticeBuoy.Radius;
            if (hit != null && hit.SpeciesId != GameIds.Boss && _context.Content.Creatures.TryGet(hit.SpeciesId, out var species))
            {
                radius = species.Stats.CollisionRadius;
            }
            var center = hit?.Position ?? _context.PracticeSpot.GetValueOrDefault();
            if (hit?.HitSegmentEnd != null)
            {
                center = origin + direction * hitDistance;
            }
            if (kind == AimGuideKind.Hit)
            {
                length = Vector2.Distance(origin, center) - radius;
            }
            return new AimGuide(kind, origin, direction, length, isStick, center, radius);
        }

        private void UpdateHover(in PlayerCommand command)
        {
            var tool = _tools[ActiveIndex];
            if (!command.IsAiming || tool == null || command.StickAimOffset != Vector2.zero)
            {
                SetHover(null, Verdict.Ok);
                return;
            }
            var creature = FindCreatureAt(command.AimPoint);
            if (creature != null)
            {
                var isSame = HoverTargetId == creature.Id && _hoverTool == tool && _hoverHp == creature.Hp
                    && _hoverMood == creature.Mood && _wasHoverTargetable == creature.IsTargetable;
                if (!isSame)
                {
                    SetHover(creature.Id, tool.Check(creature));
                    _hoverTool = tool;
                    _hoverHp = creature.Hp;
                    _hoverMood = creature.Mood;
                    _wasHoverTargetable = creature.IsTargetable;
                }
                return;
            }
            var node = FindNodeAt(command.AimPoint);
            if (node == null)
            {
                SetHover(null, Verdict.Ok);
            }
            else if (HoverTargetId != node.Id || _hoverTool != tool)
            {
                SetHover(node.Id, tool.Check(node));
                _hoverTool = tool;
            }
        }

        private void SetHover(string targetId, in Verdict verdict)
        {
            HoverTargetId = targetId;
            HoverVerdict = verdict;
        }

        private ICreature FindCreatureAt(Vector2 point)
        {
            ICreature best = null;
            var bestGap = _context.Settings.HoverPadding;
            var creatures = _context.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var gap = Vector2.Distance(creatures[i].Position, point) - creatures[i].HitRadius;
                if (creatures[i].Hp > 0f && gap <= bestGap)
                {
                    best = creatures[i];
                    bestGap = gap;
                }
            }
            return best;
        }

        private MapNode FindNodeAt(Vector2 point)
        {
            MapNode best = null;
            var bestDistance = _context.Settings.NodeRadius;
            var nodes = _context.Scene.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var distance = Vector2.Distance(nodes[i].Position, point);
                if (!nodes[i].IsDone && nodes[i].Definition.Kind == NodeKinds.Node && distance <= bestDistance)
                {
                    best = nodes[i];
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
