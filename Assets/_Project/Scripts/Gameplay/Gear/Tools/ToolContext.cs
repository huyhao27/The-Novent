using System;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>What every tool of one belt shares: who holds it, where it points and what is out there.</summary>
    public sealed class ToolContext
    {
        // A ray that ends on the surface of a solid may stop a hair short of the target behind it.
        private const float RayTolerance = 1e-4f;
        private const float MinAimDistance = 1e-3f;

        private readonly IEquipment _equipment;
        private readonly Func<Vector2, bool> _isOnScreen;
        private int _noticeSteps;
        private float _deltaTime;

        public ToolContext(
            PlayerId owner,
            IContentDatabase content,
            IRequestChannel requests,
            ICreatures creatures,
            IEquipment equipment,
            GearSettings settings,
            float resistanceScale,
            Func<Vector2, bool> isOnScreen = null)
        {
            Owner = owner;
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Requests = requests ?? throw new ArgumentNullException(nameof(requests));
            Creatures = creatures ?? throw new ArgumentNullException(nameof(creatures));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            ResistanceScale = resistanceScale;
            _isOnScreen = isOnScreen;
        }

        public PlayerId Owner { get; }
        public IContentDatabase Content { get; }
        public IRequestChannel Requests { get; }
        public ICreatures Creatures { get; }
        public GearSettings Settings { get; }

        /// <summary>Capture resistance factor for the size of the crew that left the station.</summary>
        public float ResistanceScale { get; }

        public MapScene Scene { get; set; }
        public Vector2 Origin { get; private set; }
        public Vector2? PracticeSpot { get; set; }

        /// <summary>Unit direction; zero until the first step.</summary>
        public Vector2 Aim { get; private set; }

        /// <summary>A tool found on the way has no level yet and works as level 1.</summary>
        public int LevelOf(string toolId)
        {
            return Math.Max(1, _equipment.LevelOf(toolId));
        }

        public void BeginStep(IFlyer flyer, in PlayerCommand command, float deltaTime)
        {
            _deltaTime = deltaTime;
            _noticeSteps = Math.Max(0, _noticeSteps - 1);
            Origin = flyer.Position;
            if (Aim == Vector2.zero || (command.IsStickAimSource && !command.IsAiming))
            {
                Aim = flyer.Facing;
            }
            if (!command.IsAiming)
            {
                return;
            }
            var toPointer = command.AimOffsetFrom(Origin);
            var distance = toPointer.magnitude;
            if (distance > MinAimDistance)
            {
                Aim = toPointer / distance;
            }
        }

        /// <summary>First living creature on the aim line within range, unless a solid is in between.</summary>
        /// <param name="isSeenOnly">Skips creatures outside the shooter's picture.</param>
        public ICreature FindCreature(float range, bool isSeenOnly = false)
        {
            return FindCreature(range, isSeenOnly, out _);
        }

        public ICreature FindCreature(float range, bool isSeenOnly, out float bestDistance)
        {
            ICreature best = null;
            bestDistance = range;
            var creatures = Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var creature = creatures[i];
                if (creature.Hp > 0f
                    && (!isSeenOnly || _isOnScreen == null || _isOnScreen(creature.Position))
                    && TryHitCreature(creature, out var distance)
                    && distance <= bestDistance)
                {
                    best = creature;
                    bestDistance = distance;
                }
            }
            return best != null && IsClear(Aim, bestDistance) ? best : null;
        }

        public bool TryHitPracticeBuoy(float range, bool isSeenOnly, out float distance)
        {
            distance = 0f;
            return PracticeSpot is Vector2 spot
                && (!isSeenOnly || _isOnScreen == null || _isOnScreen(spot))
                && RayMath.TryHitCircle(Origin, Aim, spot, PracticeBuoy.Radius, out distance)
                && distance <= range && IsClear(Aim, distance);
        }

        private bool TryHitCreature(ICreature creature, out float distance)
        {
            return creature.HitSegmentEnd is Vector2 end
                ? RayMath.TryHitCapsule(Origin, Aim, creature.Position, end, creature.HitRadius, out distance)
                : RayMath.TryHitCircle(Origin, Aim, creature.Position, creature.HitRadius, out distance);
        }

        /// <summary>First unbroken node on the aim line within range.</summary>
        public MapNode FindNode(float range)
        {
            MapNode best = null;
            var bestDistance = range;
            var nodes = Scene.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (!node.IsDone
                    && node.Definition.Kind == NodeKinds.Node
                    && RayMath.TryHitCircle(Origin, Aim, node.Position, Settings.NodeRadius, out var distance)
                    && distance <= bestDistance)
                {
                    best = node;
                    bestDistance = distance;
                }
            }
            return best;
        }

        /// <summary>Nothing solid from the owner to that distance along a unit direction.</summary>
        public bool IsClear(Vector2 direction, float distance)
        {
            return distance <= 0f
                || Scene.Geometry.RayDistance(Origin, direction, distance) >= distance - RayTolerance;
        }

        /// <summary>
        /// Asks the host to take HP and returns what the creature has left. Clients see the real HP later,
        /// so the answer counts this shot in either way.
        /// </summary>
        public float Damage(ICreature creature, float amount, string toolId)
        {
            if (!creature.IsTargetable)
            {
                PostNotice(GearText.Shielded.Reason);
                if (creature.SpeciesId == GameIds.Boss)
                {
                    Requests.Send(new DamageCreatureRequest { CreatureId = creature.Id, ToolId = toolId, Amount = amount });
                }
                return creature.Hp;
            }
            var expected = creature.Hp - amount;
            Requests.Send(new DamageCreatureRequest { CreatureId = creature.Id, ToolId = toolId, Amount = amount });
            return Mathf.Min(expected, creature.Hp);
        }

        public void PublishShot(string toolId, ICreature hit)
        {
            if (hit != null && PracticeSpot.HasValue)
            {
                PracticeSpot = null;
                PracticeBuoy.Learn();
            }
            EventBus<ToolFiredEvent>.Publish(new ToolFiredEvent(Owner, toolId, Origin, Aim, hit?.Id));
        }

        public void PublishPracticeShot(string toolId)
        {
            PracticeSpot = null;
            PracticeBuoy.Learn();
            EventBus<ToolFiredEvent>.Publish(new ToolFiredEvent(Owner, toolId, Origin, Aim, null, isPracticeHit: true));
        }

        /// <summary>Before the request: the node may be gone after it.</summary>
        public void PublishBite(string toolId, MapNode node)
        {
            EventBus<NodeDamagedEvent>.Publish(new NodeDamagedEvent(Owner, node.Id, toolId));
        }

        public void PublishResisted(string toolId, ICreature creature)
        {
            EventBus<CreatureResistedEvent>.Publish(
                new CreatureResistedEvent(Owner, creature.Id, creature.SpeciesId, toolId, creature.Position));
        }

        public void PostNotice(TextRef reason)
        {
            _noticeSteps = SimulationSteps.From(Settings.NoticeSeconds, _deltaTime);
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(reason, NoticeKind.Warning));
        }

        /// <summary>For a reason that holds while the trigger is held: shown again only when the last notice is gone.</summary>
        public void KeepNotice(TextRef reason)
        {
            if (_noticeSteps == 0)
            {
                PostNotice(reason);
            }
        }
    }
}
