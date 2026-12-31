using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>Hands on the keys during a trip. Everything here ends in a PlayerCommand.</summary>
    internal sealed class Pilot
    {
        private const float MaxSpeed = 4.8f;
        private const float Braking = 9f;
        private const float DodgeAt = 0.96f;
        private const int LookAheadSteps = 5;

        private readonly AutoplayGame _game;
        private readonly TripLog _log;
        private readonly List<Vector2> _path = new();
        private MapScene _scene;
        private int _step;

        public Pilot(AutoplayGame game, TripLog log)
        {
            _game = game;
            _log = log;
        }

        /// <summary>Called after every step.</summary>
        public Action Stepped { get; set; }

        public Navigator Ways { get; private set; }

        public bool IsOut => _game.Expedition.Current != null;

        public Vector2 Position => _game.Flyer.Position;

        public MapScene Scene => _game.Map.Current;

        /// <summary>Doors change the ways too, so call it after one opened.</summary>
        public void ReadMap()
        {
            _scene = _game.Map.Current;
            Ways = new Navigator(_scene);
        }

        public void Survey()
        {
            if (_scene != _game.Map.Current)
            {
                ReadMap();
            }
            Ways.Survey(Position);
        }

        /// <summary>One step. Returns false once the trip is over.</summary>
        public bool Step(PlayerCommand command)
        {
            if (!IsOut)
            {
                return false;
            }
            Dodge(ref command);
            _game.Step(command);
            _step++;
            if (!IsOut)
            {
                return false;
            }
            _log.Watch(_game.Flyer);
            Stepped?.Invoke();
            return IsOut;
        }

        public void Wait(float seconds)
        {
            var end = _game.Seconds + seconds;
            while (_game.Seconds < end && Step(default))
            {
            }
        }

        /// <summary>Flies there along the open ways. False when the trip ended, the way is closed or it takes far too long.</summary>
        public bool FlyTo(Vector2 target, float reach, Func<bool> isEnough = null)
        {
            for (var attempt = 0; attempt < 4 && IsOut; attempt++)
            {
                Survey();
                var distance = Ways.DistanceTo(target);
                if (float.IsInfinity(distance) || !Ways.TryGetPath(target, _path))
                {
                    return false;
                }
                if (Follow(reach, 3f + distance / 2f, isEnough))
                {
                    return true;
                }
            }
            return false;
        }

        private bool Follow(float reach, float limit, Func<bool> isEnough)
        {
            var scene = _scene;
            var end = _game.Seconds + limit;
            var index = 0;
            var best = float.MaxValue;
            var bestAt = _game.Seconds;
            var target = _path[_path.Count - 1];
            while (IsOut && _game.Map.Current == scene && _game.Seconds < end)
            {
                if (Vector2.Distance(Position, target) <= reach || (isEnough != null && isEnough()))
                {
                    return true;
                }
                if (_step % LookAheadSteps == 0)
                {
                    while (index + 1 < _path.Count && IsClear(_path[index + 1]))
                    {
                        index++;
                    }
                }
                if (index + 1 < _path.Count && Vector2.Distance(Position, _path[index]) < 0.5f)
                {
                    index++;
                }
                // No headway for a while: knocked off the path. The caller plans again from here.
                var left = (_path.Count - index) * 100f + Vector2.Distance(Position, _path[index]);
                if (left < best - 0.3f)
                {
                    best = left;
                    bestAt = _game.Seconds;
                }
                else if (_game.Seconds - bestAt > 2.5f)
                {
                    return false;
                }
                if (!Step(new PlayerCommand { Move = Towards(_path[index], index == _path.Count - 1 ? reach * 0.5f : 0f) }))
                {
                    return false;
                }
            }
            return false;
        }

        /// <summary>Steering that arrives instead of flying past.</summary>
        public Vector2 Towards(Vector2 target, float stopAt = 0f)
        {
            var offset = target - Position;
            var distance = Mathf.Max(0f, offset.magnitude - stopAt);
            if (distance < 0.02f)
            {
                return Vector2.zero;
            }
            return offset.normalized * Mathf.Clamp01(Mathf.Sqrt(2f * Braking * distance) / MaxSpeed);
        }

        public bool IsClear(Vector2 target)
        {
            return !Scene.Geometry.Sweep(Position, target - Position, 0.45f, 0f).HasHit;
        }

        /// <summary>Uses what the prompt offers: flies up to it and holds the key while the prompt is the wanted one.</summary>
        public bool Use(string kind, string id, Func<Vector2> place, Func<bool> isDone, float limit,
            InteractionButton button = InteractionButton.Interact)
        {
            var end = _game.Seconds + limit;
            while (IsOut && !isDone())
            {
                if (_game.Seconds > end)
                {
                    return false;
                }
                var isOffered = Offers(kind, id, button);
                var isHeld = isOffered && _game.CanHold(button);
                var command = new PlayerCommand { Move = Towards(place(), isOffered ? 0.6f : 0f) };
                if (button == InteractionButton.Recall)
                {
                    command.RecallHeld = isHeld;
                }
                else if (button == InteractionButton.Bottle)
                {
                    command.BottleHeld = isHeld;
                }
                else
                {
                    command.InteractHeld = isHeld;
                }
                Step(command);
            }
            // Let go, so the next use starts with a press.
            Step(default);
            return true;
        }

        public bool Offers(string kind, string id, InteractionButton button = InteractionButton.Interact)
        {
            var prompts = _game.Interactions.Prompts;
            for (var i = 0; i < prompts.Count; i++)
            {
                if (prompts[i].Button == button)
                {
                    return prompts[i].Kind == kind && (id == null || prompts[i].TargetId == id)
                        && prompts[i].Availability.IsOk;
                }
            }
            return false;
        }

        /// <summary>The slot holding a tool, 1 to 4, or 0.</summary>
        public int SlotOf(string toolId)
        {
            var slots = _game.Gear.Belt.Slots;
            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i] == toolId)
                {
                    return i + 1;
                }
            }
            return 0;
        }

        // A telegraphed attack is dodged with a dash just as its direction locks.
        private void Dodge(ref PlayerCommand command)
        {
            var flyer = _game.Flyer;
            if (flyer.DashCooldownRemaining > 0f || flyer.TowedPodId != null || flyer.State != FlyerState.Flying)
            {
                return;
            }
            var creatures = _game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var attack = creatures[i].Attack;
                if (!attack.HasValue || attack.Value.IsActive || attack.Value.Progress < DodgeAt
                    || Vector2.Distance(attack.Value.Origin, flyer.Position) > Mathf.Max(attack.Value.Length, attack.Value.Radius) + 0.6f
                    || IsBesideStrip(attack.Value, flyer.Position))
                {
                    continue;
                }
                command.Move = DodgeDirection(attack.Value, flyer.Position);
                command.DashPressed = true;
                // A dash would break the hold anyway.
                command.InteractHeld = false;
                return;
            }
        }

        // Already out of the marked ground: a dash would only cost Oxy.
        private static bool IsBesideStrip(in AttackView attack, Vector2 position)
        {
            var offset = position - attack.Origin;
            var across = Mathf.Abs(offset.x * attack.Direction.y - offset.y * attack.Direction.x);
            return attack.Radius <= 0f && attack.Angle <= 0f && across > attack.Width / 2f + 0.8f;
        }

        private Vector2 DodgeDirection(in AttackView attack, Vector2 position)
        {
            var away = (position - attack.Origin).normalized;
            if (away == Vector2.zero)
            {
                away = Vector2.right;
            }
            // Cones and blasts end at their reach; a lunge follows its line.
            if (attack.Radius > 0f || attack.Angle > 0f)
            {
                return away;
            }
            var side = new Vector2(-away.y, away.x);
            var room = Scene.Geometry;
            return room.RayDistance(position, side, 5f) >= room.RayDistance(position, -side, 5f) ? side : -side;
        }
    }
}
