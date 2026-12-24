using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>Mines, opens and picks things up.</summary>
    internal sealed class Gatherer
    {
        private const float DropSearch = 6f;

        private readonly AutoplayGame _game;
        private readonly Pilot _pilot;
        private readonly TripLog _log;

        public Gatherer(AutoplayGame game, Pilot pilot, TripLog log)
        {
            _game = game;
            _pilot = pilot;
            _log = log;
        }

        /// <summary>Seconds of work at the node, or infinity when the player has not the right tool with them.</summary>
        public float WorkSeconds(MapNode node)
        {
            var definition = node.Definition;
            if (definition.Kind == "Loose")
            {
                return 0.5f;
            }
            if (definition.Kind == "Container")
            {
                return definition.RequiredTier > 1 ? float.PositiveInfinity : definition.OpenHoldSeconds + 2f;
            }
            var tool = ToolFor(definition, out var damagePerSecond);
            return tool == null ? float.PositiveInfinity : node.Durability / damagePerSecond + 2f;
        }

        public bool Gather(MapNode node)
        {
            if (!_pilot.FlyTo(node.Position, node.Definition.Kind == "Node" ? 1.5f : 1.1f, () => IsAtWork(node)))
            {
                return false;
            }
            var isTaken = node.Definition.Kind == "Node" ? Mine(node) : Open(node);
            if (isTaken)
            {
                _log.Mined++;
                PickDrops();
            }
            return isTaken;
        }

        /// <summary>Picks up what lies around, as long as it fits.</summary>
        public void PickDrops()
        {
            // Fresh drops fly apart first.
            _pilot.Wait(0.3f);
            for (var i = 0; i < 12 && _pilot.IsOut; i++)
            {
                var drop = NearestDrop();
                if (drop == null || !Pick(drop))
                {
                    return;
                }
            }
        }

        private bool Pick(GroundDrop drop)
        {
            _pilot.FlyTo(drop.Position, 1.2f, () => _pilot.Offers(InteractionKinds.Drop, null));
            var before = _game.Gear.Drops.Count;
            return _pilot.Use(InteractionKinds.Drop, null, () => drop.Position,
                () => _game.Gear.Drops.Count < before, 4f);
        }

        private bool Open(MapNode node)
        {
            return _pilot.Use(node.Definition.Kind == "Loose" ? InteractionKinds.Loose : InteractionKinds.Container, node.Id,
                () => node.Position, () => node.IsDone, 14f);
        }

        private bool Mine(MapNode node)
        {
            var slot = _pilot.SlotOf(ToolFor(node.Definition, out var damage));
            var end = _game.Seconds + node.Durability / damage * 2.5f + 3f;
            while (!node.IsDone)
            {
                if (_game.Seconds > end)
                {
                    return false;
                }
                var isActive = _game.Gear.Belt.ActiveIndex == slot - 1;
                var command = new PlayerCommand
                {
                    Move = _pilot.Towards(node.Position, 1.3f),
                    IsAiming = true,
                    AimPoint = node.Position,
                    FireHeld = isActive,
                    Slot = isActive ? 0 : slot
                };
                if (!_pilot.Step(command))
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsAtWork(MapNode node)
        {
            var distance = Vector2.Distance(_pilot.Position, node.Position);
            return distance < 1.7f && node.Definition.Kind == "Node"
                && _pilot.Scene.Geometry.HasLineOfSight(_pilot.Position, node.Position);
        }

        private string ToolFor(ResourceNodeDef definition, out float damagePerSecond)
        {
            var slots = _game.Gear.Belt.Slots;
            for (var i = 0; i < slots.Count; i++)
            {
                if (string.IsNullOrEmpty(slots[i]))
                {
                    continue;
                }
                var level = Mathf.Max(1, _game.Equipment.LevelOf(slots[i]));
                var stats = slots[i] is GameIds.PlasmaTether or GameIds.PlasmaRifle or GameIds.StasisGun
                    ? null
                    : _game.Content.Mining(slots[i], level);
                if (stats != null && stats.Tier >= definition.RequiredTier && Fits(stats, definition.RequiredToolTag))
                {
                    damagePerSecond = stats.Damage / stats.HitInterval;
                    return slots[i];
                }
            }
            damagePerSecond = 0f;
            return null;
        }

        private static bool Fits(MiningLevelDef stats, string tag)
        {
            foreach (var candidate in stats.ResourceTags)
            {
                if (candidate == tag)
                {
                    return true;
                }
            }
            return false;
        }

        private GroundDrop NearestDrop()
        {
            GroundDrop best = null;
            var bestDistance = DropSearch;
            var cargo = _game.Gear.Cargo;
            foreach (var drop in _game.Gear.Drops)
            {
                var distance = Vector2.Distance(drop.Position, _pilot.Position);
                var fits = drop.Specimen.HasValue
                    ? drop.Specimen.Value.WeightGrams <= cargo.CapacityGrams - cargo.UsedGrams
                    : cargo.FitCount(drop.Item.ItemId, drop.Item.Quantity) > 0;
                if (drop.SceneId == _pilot.Scene.Id && fits && distance < bestDistance)
                {
                    best = drop;
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
