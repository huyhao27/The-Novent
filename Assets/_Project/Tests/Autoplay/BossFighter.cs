using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// Scrapmaw the way the design means it: anchors with the Tether from outside its sweep, then bait the
    /// lunge or the room core and shoot while the core is open.
    /// </summary>
    internal sealed class BossFighter
    {
        private const float LimitSeconds = 260f;
        private const float SafeFromCore = 5f;
        private const float RetreatOxygen = 40f;
        private const float WallGap = 1.2f;

        private readonly AutoplayGame _game;
        private readonly Pilot _pilot;
        private readonly TripLog _log;
        private int _step;

        public BossFighter(AutoplayGame game, Pilot pilot, TripLog log)
        {
            _game = game;
            _pilot = pilot;
            _log = log;
        }

        /// <summary>True when the boss is dead. Gives up while there is Oxy for the way home.</summary>
        public bool Fight()
        {
            var boss = _game.Creatures.Boss;
            if (boss == null || !_pilot.FlyTo(boss.RoomCorePosition + new Vector2(-6f, -3.5f), 0.8f))
            {
                _log.Note("boss room not reachable");
                return false;
            }
            var start = _game.Seconds;
            var phaseTwoAt = 0f;
            while (_pilot.IsOut && _game.Creatures.TryGet(GameIds.Boss, out _))
            {
                if (_game.Flyer.Oxygen < RetreatOxygen || _game.Seconds - start > LimitSeconds)
                {
                    _log.Note($"gave up on the boss in phase {boss.Phase}, anchors {boss.AnchorsLeft}, after {_game.Seconds - start:0}s");
                    return false;
                }
                if (boss.Phase == 2 && phaseTwoAt == 0f)
                {
                    phaseTwoAt = _game.Seconds;
                    _log.Note($"anchors down after {phaseTwoAt - start:0}s, Oxy {_game.Flyer.Oxygen:0}");
                }
                _step++;
                _pilot.Step(boss.Phase == 2 ? Loose(boss) : Anchored(boss));
            }
            if (!_pilot.IsOut)
            {
                return false;
            }
            _log.Note($"Scrapmaw down after {_game.Seconds - start:0}s, Oxy {_game.Flyer.Oxygen:0}");
            return true;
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
            _game.Creatures.TryGet(GameIds.Boss, out var body);
            var core = boss.RoomCorePosition;
            // Staying across the core from the boss pulls it into the blast.
            var away = core - boss.Position;
            away = away.magnitude < 0.5f ? Vector2.left : away.normalized;
            var place = core + new Vector2(away.x * 6.2f, Mathf.Clamp(away.y * 6.2f, -4.6f, 4.6f));
            PlayerCommand command;
            if (boss.IsCoreOpen && body != null)
            {
                var hasAmmo = _game.Gear.Belt.ActiveToolId != GameIds.PlasmaRifle || _game.Gear.Belt.Ammo > 0;
                var weapon = _pilot.SlotOf(GameIds.PlasmaRifle) > 0 && hasAmmo ? GameIds.PlasmaRifle : GameIds.PlasmaTether;
                command = Shoot(weapon, body);
                var offset = _pilot.Position - body.Position;
                place = offset.magnitude > 5f || !_pilot.Scene.Geometry.HasLineOfSight(_pilot.Position, body.Position)
                    ? body.Position + (offset.magnitude > 0.1f ? offset.normalized : Vector2.left) * 3f
                    : _pilot.Position;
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
            var fromCore = _pilot.Position - core;
            var blast = boss.RoomCoreAttack;
            if (blast.HasValue && fromCore.magnitude < boss.RoomCoreRange + 0.8f)
            {
                return fromCore.normalized;
            }
            var step = _pilot.Towards(place);
            var isBlocked = !_pilot.IsClear(place) || CutsThrough(core, place, boss.Phase == 2 ? 2f : SafeFromCore - 0.6f);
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
            var room = _pilot.Scene.Geometry;
            if (Mathf.Abs(move.x) > 0.01f && room.RayDistance(_pilot.Position, new Vector2(Mathf.Sign(move.x), 0f), WallGap) < WallGap)
            {
                move.x = 0f;
                move.y = Mathf.Sign(move.y);
            }
            else if (Mathf.Abs(move.y) > 0.01f && room.RayDistance(_pilot.Position, new Vector2(0f, Mathf.Sign(move.y)), WallGap) < WallGap)
            {
                move.y = 0f;
                move.x = Mathf.Sign(move.x);
            }
            return move;
        }

        private bool CutsThrough(Vector2 core, Vector2 place, float radius)
        {
            var from = _pilot.Position;
            var line = place - from;
            var t = Mathf.Clamp01(Vector2.Dot(core - from, line) / Mathf.Max(0.01f, line.sqrMagnitude));
            return t > 0f && t < 1f && Vector2.Distance(from + line * t, core) < radius;
        }

        private PlayerCommand Shoot(string toolId, ICreature target)
        {
            var isActive = _game.Gear.Belt.ActiveToolId == toolId;
            var isInRange = Vector2.Distance(_pilot.Position, target.Position) - target.HitRadius < _game.Gear.Belt.Range;
            return new PlayerCommand
            {
                IsAiming = true,
                AimPoint = target.Position,
                Slot = SlotIfNeeded(toolId),
                FireHeld = isActive && isInRange && _step % 2 == 0
            };
        }

        private int SlotIfNeeded(string toolId)
        {
            return _game.Gear.Belt.ActiveToolId == toolId ? 0 : _pilot.SlotOf(toolId);
        }

        private ICreature NearestAnchor(IBoss boss)
        {
            ICreature best = null;
            var bestDistance = float.MaxValue;
            foreach (var creature in _game.Creatures.Active)
            {
                var distance = Vector2.Distance(creature.Position, _pilot.Position);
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
