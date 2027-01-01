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
    /// Scrapmaw in the running game: anchors with the Tether from outside its sweep, then baits the charge into
    /// a wall and shoots while the core is open. Same moves as the headless bot's BossFighter.
    /// </summary>
    internal sealed class BossRoutine
    {
        private const float SafeFromCore = 5f;
        private const float WallGap = 1.2f;
        private const float DodgeMargin = 1f;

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
                yield return Boss.Phase == 2 ? Loose(Boss) : Anchored(Boss);
            }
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
            var dodge = default(PlayerCommand);
            if (_creatures.TryGet(GameIds.Boss, out var body) && body.Attack is AttackView attack
                && TryDodge(attack, ref dodge) && dodge.Move != Vector2.zero)
            {
                command.Move = dodge.Move;
            }
            return command;
        }

        private PlayerCommand Loose(IBoss boss)
        {
            _creatures.TryGet(GameIds.Boss, out var body);
            PlayerCommand command;
            Vector2 place;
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
                if (body?.Attack is AttackView attack && TryDodge(attack, ref command))
                {
                    return command;
                }
                place = OpenPlace(boss);
            }
            command.Move = MoveTo(boss, place);
            return command;
        }

        // The aim is locked when the warning starts, so leaving the marked ground is enough.
        private bool TryDodge(in AttackView attack, ref PlayerCommand command)
        {
            var offset = Position - attack.Origin;
            if (attack.Width <= 0f)
            {
                if (offset.magnitude > attack.Radius + DodgeMargin)
                {
                    return false;
                }
                command.Move = KeepOffWalls(offset.magnitude > 0.1f ? offset.normalized : Vector2.left);
                return true;
            }
            var side = new Vector2(-attack.Direction.y, attack.Direction.x);
            var across = Vector2.Dot(offset, side);
            var clear = attack.Width / 2f + DodgeMargin;
            if (Mathf.Abs(across) > clear || Vector2.Dot(offset, attack.Direction) < 0f)
            {
                return true;
            }
            // The nearer edge, unless a wall leaves no room there.
            var turn = across >= 0f ? 1f : -1f;
            var needed = clear - Mathf.Abs(across) + WallGap;
            if (_scene.Geometry.RayDistance(Position, side * turn, needed) < needed)
            {
                turn = -turn;
            }
            command.Move = side * turn;
            return true;
        }

        // Clear of the room core's blast, with nothing between it and the boss: only then does the boss charge.
        private Vector2 OpenPlace(IBoss boss)
        {
            var core = boss.RoomCorePosition;
            var best = Position;
            var bestDistance = float.MaxValue;
            for (var angle = 0; angle < 360; angle += 30)
            {
                var way = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                var place = core + new Vector2(way.x * 6f, way.y * 4.6f);
                var distance = Vector2.Distance(place, Position);
                if (distance < bestDistance && Vector2.Distance(place, boss.Position) > 4.5f && IsClear(place)
                    && !IsNearLine(core, boss.Position, place, 2.6f))
                {
                    best = place;
                    bestDistance = distance;
                }
            }
            return best;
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
            var isBlocked = !IsClear(place) || CutsThrough(core, place, boss.Phase == 2 ? 2f : SafeFromCore - 0.6f);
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

        private bool IsClear(Vector2 place)
        {
            return !_scene.Geometry.Sweep(Position, place - Position, 0.45f, 0f).HasHit;
        }

        private bool CutsThrough(Vector2 core, Vector2 place, float radius)
        {
            return IsNearLine(core, Position, place, radius);
        }

        private static bool IsNearLine(Vector2 core, Vector2 from, Vector2 place, float radius)
        {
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
