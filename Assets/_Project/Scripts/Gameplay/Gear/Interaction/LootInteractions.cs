using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Gear.Interaction
{
    /// <summary>Opening containers and picking up loose items and drops.</summary>
    public sealed class LootInteractions : IInteractionProvider
    {
        private readonly GearSystem _gear;
        private readonly IRequestChannel _requests;

        public LootInteractions(GearSystem gear, IRequestChannel requests)
        {
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            var cargo = _gear.Cargo;
            if (!_gear.IsRunning || cargo == null)
            {
                return;
            }

            var container = FindNode(actor.Position, NodeKinds.Container, out _);
            if (container != null)
            {
                options.Add(new InteractionOption(
                    InteractionKinds.Container, container.Id, container.Position, InteractionPriority.Container,
                    container.Definition.OpenHoldSeconds, availability: _gear.CheckContainer(container)));
            }

            // Loose items and drops answer to the same press, so the nearer one is offered whatever its kind.
            var loose = FindNode(actor.Position, NodeKinds.Loose, out var looseDistance);
            var drop = FindDrop(actor.Position, out var dropDistance);
            if (loose != null && (drop == null || looseDistance <= dropDistance))
            {
                options.Add(new InteractionOption(
                    InteractionKinds.Loose, loose.Id, loose.Position, InteractionPriority.Loose,
                    availability: FitsAny(cargo, loose) ? Verdict.Ok : GearText.CargoFull));
            }
            else if (drop != null)
            {
                options.Add(new InteractionOption(
                    InteractionKinds.Drop, drop.Id, drop.Position, InteractionPriority.Drop,
                    availability: Fits(cargo, drop) ? Verdict.Ok : GearText.CargoFull));
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            if (!_gear.IsRunning || option.Kind != InteractionKinds.Container
                || Vector2.Distance(actor.Position, option.Position) > _gear.Settings.PickRange)
            {
                return false;
            }
            var nodes = _gear.Scene.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Id == option.TargetId)
                {
                    return !nodes[i].IsDone;
                }
            }
            return false;
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            if (option.Kind == InteractionKinds.Drop)
            {
                _requests.Send(new PickDropRequest { DropId = option.TargetId });
            }
            else
            {
                _requests.Send(new TakeNodeRequest { NodeId = option.TargetId });
            }
        }

        private MapNode FindNode(Vector2 from, string kind, out float distance)
        {
            MapNode best = null;
            distance = _gear.Settings.PickRange;
            var nodes = _gear.Scene.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var candidate = Vector2.Distance(nodes[i].Position, from);
                if (candidate <= distance && !nodes[i].IsDone && nodes[i].Definition.Kind == kind)
                {
                    best = nodes[i];
                    distance = candidate;
                }
            }
            return best;
        }

        private GroundDrop FindDrop(Vector2 from, out float distance)
        {
            GroundDrop best = null;
            distance = _gear.Settings.PickRange;
            var drops = _gear.Drops;
            for (var i = 0; i < drops.Count; i++)
            {
                var candidate = Vector2.Distance(drops[i].Position, from);
                if (candidate <= distance && drops[i].SceneId == _gear.Scene.Id)
                {
                    best = drops[i];
                    distance = candidate;
                }
            }
            return best;
        }

        // One fitting unit is enough: the rest is left as a drop.
        private static bool FitsAny(ICargo cargo, MapNode node)
        {
            for (var i = 0; i < node.Loot.Count; i++)
            {
                if (cargo.FitCount(node.Loot[i].ItemId, node.Loot[i].Quantity) > 0)
                {
                    return true;
                }
            }
            return node.Loot.Count == 0;
        }

        private static bool Fits(ICargo cargo, GroundDrop drop)
        {
            return drop.Specimen.HasValue
                ? drop.Specimen.Value.WeightGrams <= cargo.CapacityGrams - cargo.UsedGrams
                : cargo.FitCount(drop.Item.ItemId, drop.Item.Quantity) > 0;
        }
    }
}
