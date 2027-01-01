using System.Collections.Generic;
using System.Linq;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.DevTools.Play
{
    /// <summary>
    /// Scrapmaw in the running game: anchors with the Tether from outside its sweep, then baits the lunge or the
    /// room core and shoots while the core is open. Same moves as the headless bot's BossFighter.
    /// </summary>
    internal sealed class BossRoutine
    {
        private const float SafeFromCore = 5f;
        private const float WallGap = 1.2f;
        private const float DodgeAt = 0.8f;

        private readonly ICreatures _creatures = Services.Get<ICreatures>();
        private readonly IGear _gear = Services.Get<IGear>();
        private readonly IInteractions _interactions = Services.Get<IInteractions>();
        private readonly MapScene _scene = Services.Get<ITripMap>().Current;
        private int _step;

        public IBoss Boss => _creatures.Boss;

        private Vector2 Position => _interactions.Actor.Position;

        public IEnumerator<PlayerCommand> Fight()
        {
            while (_interactions.Actor != null && _creatures.TryGet(GameIds.Boss, out _))
            {
                _step++;
                yield return Dodge(Boss.Phase == 2 ? Loose(Boss) : Anchored(Boss));
            }
        }

        // Sideways or out of a telegraphed attack, just as its direction locks.
        private PlayerCommand Dodge(PlayerCommand command)
        {
            foreach (var creature in _creatures.Active)
            {
                var attack = creature.Attack;
                if (!attack.HasValue || attack.Value.IsActive || attack.Value.Progress < DodgeAt
                    || Vector2.Distance(attack.Value.Origin, Position) > Mathf.Max(attack.Value.Length, attack.Value.Radius) + 0.6f)
                {
                    continue;
                }
                var away = (Position - attack.Value.Origin).normalized;
                var side = new Vector2(-away.y, away.x);
                var room = _scene.Geometry;
                var isLine = attack.Value.Radius <= 0f && attack.Value.Angle <= 0f;
                command.Move = !isLine ? away
                    : room.RayDistance(Position, side, 5f) >= room.RayDistance(Position, -side, 5f) ? side : -side;
                command.DashPressed = true;
                break;
            }
            return command;
        }

        private int SlotOf(string toolId)
        {
            return 1 + _gear.Belt.Slots.ToList().IndexOf(toolId);
        }

        private PlayerCommand Anchored(IBoss boss)
        {
            var target = NearestAnchor(boss);
            if (target == null)
            {
                return default;
            }
            // Off the line through the core, so the core does not cover the anchor.
            var outwards = target.Position - boss.RoomCorePosition;
            var side = Mathf.Abs(outwards.y) > Mathf.Abs(outwards.x)
                ? new Vector2(-4.8f, outwards.y * 0.75f)
                : new Vector2(outwards.x * 0.75f, -4.3f);
            var command = Shoot(GameIds.PlasmaTether, target);
            command.Move = MoveTo(boss, boss.RoomCorePosition + side);
            return command;
        }

        private PlayerCommand Loose(IBoss boss)
        {
            _creatures.TryGet(GameIds.Boss, out var body);
            var core = boss.RoomCorePosition;
            // Staying across the core from the boss pulls it into the blast.
            var away = core - boss.Position;
            away = away.magnitude < 0.5f ? Vector2.left : away.normalized;
            var place = core + new Vector2(away.x * 6.2f, Mathf.Clamp(away.y * 6.2f, -4.6f, 4.6f));
            PlayerCommand command;
            if (boss.IsCoreOpen && body != null)
            {
                var hasAmmo = _gear.Belt.ActiveToolId != GameIds.PlasmaRifle || _gear.Belt.Ammo > 0;
                var weapon = SlotOf(GameIds.PlasmaRifle) > 0 && hasAmmo ? GameIds.PlasmaRifle : GameIds.PlasmaTether;
                command = Shoot(weapon, body);
                var offset = Position - body.Position;
                place = offset.magnitude > 5f || !_scene.Geometry.HasLineOfSight(Position, body.Position)
                    ? body.Position + (offset.magnitude > 0.1f ? offset.normalized : Vector2.left) * 3f
                    : Position;
            }
            else
            {
                command = new PlayerCommand { Slot = SlotIfNeeded(GameIds.PlasmaRifle) };
            }
            command.Move = MoveTo(boss, place);
            return command;
        }

        // Straight there, except out of the blast and around the core.
        private Vector2 MoveTo(IBoss boss, Vector2 place)
        {
            var core = boss.RoomCorePosition;
            var fromCore = Position - core;
            var blast = boss.RoomCoreAttack;
            if (blast.HasValue && fromCore.magnitude < boss.RoomCoreRange + 0.8f)
            {
                return fromCore.normalized;
            }
            var step = Vector2.ClampMagnitude(place - Position, 1f);
            var isBlocked = !_scene.Geometry.HasLineOfSight(Position, place) || CutsThrough(core, place, boss.Phase == 2 ? 2f : SafeFromCore - 0.6f);
            if (!isBlocked)
            {
                return step;
            }
            var turn = Vector3.Cross(fromCore, place - core).z >= 0f ? 1f : -1f;
            var around = new Vector2(-fromCore.y, fromCore.x).normalized * turn;
            var toRing = fromCore.normalized * Mathf.Clamp(SafeFromCore - fromCore.magnitude, -1f, 1f);
            var move = Vector2.ClampMagnitude(around + toRing, 1f);
            return KeepOffWalls(move);
        }

        private Vector2 KeepOffWalls(Vector2 move)
        {
            var room = _scene.Geometry;
            if (Mathf.Abs(move.x) > 0.01f && room.RayDistance(Position, new Vector2(Mathf.Sign(move.x), 0f), WallGap) < WallGap)
            {
                move.x = 0f;
                move.y = Mathf.Sign(move.y);
            }
            else if (Mathf.Abs(move.y) > 0.01f && room.RayDistance(Position, new Vector2(0f, Mathf.Sign(move.y)), WallGap) < WallGap)
            {
                move.y = 0f;
                move.x = Mathf.Sign(move.x);
            }
            return move;
        }

        private bool CutsThrough(Vector2 core, Vector2 place, float radius)
        {
            var from = Position;
            var line = place - from;
            var t = Mathf.Clamp01(Vector2.Dot(core - from, line) / Mathf.Max(0.01f, line.sqrMagnitude));
            return t > 0f && t < 1f && Vector2.Distance(from + line * t, core) < radius;
        }

        private PlayerCommand Shoot(string toolId, ICreature target)
        {
            var isActive = _gear.Belt.ActiveToolId == toolId;
            var isInRange = Vector2.Distance(Position, target.Position) - target.HitRadius < _gear.Belt.Range;
            var isFiring = isActive && isInRange && _step % 2 == 0;
            return new PlayerCommand
            {
                IsAiming = true,
                AimPoint = target.Position,
                Slot = SlotIfNeeded(toolId),
                FirePressed = isFiring,
                FireHeld = isFiring
            };
        }

        private int SlotIfNeeded(string toolId)
        {
            return _gear.Belt.ActiveToolId == toolId ? 0 : SlotOf(toolId);
        }

        private ICreature NearestAnchor(IBoss boss)
        {
            ICreature best = null;
            var bestDistance = float.MaxValue;
            foreach (var creature in _creatures.Active)
            {
                var distance = Vector2.Distance(creature.Position, Position);
                if (creature.Id.StartsWith(boss.Id + ":", System.StringComparison.Ordinal) && creature.Hp > 0f && distance < bestDistance)
                {
                    best = creature;
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
