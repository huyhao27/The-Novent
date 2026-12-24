using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>Catches creatures with the Tether: pulse, then hold and keep the aim on them.</summary>
    internal sealed class Hunter
    {
        private const float LimitSeconds = 14f;

        private readonly AutoplayGame _game;
        private readonly Pilot _pilot;
        private readonly TripLog _log;

        public Hunter(AutoplayGame game, Pilot pilot, TripLog log)
        {
            _game = game;
            _pilot = pilot;
            _log = log;
        }

        /// <summary>The nearest one in view that the Tether can take and the cargo can carry, or null.</summary>
        public ICreature FindPrey()
        {
            ICreature best = null;
            var bestDistance = 9f;
            var cargo = _game.Gear.Cargo;
            foreach (var creature in _game.Creatures.Active)
            {
                var distance = Vector2.Distance(creature.Position, _pilot.Position);
                if (distance < bestDistance && creature.SceneId == _pilot.Scene.Id && creature.Hp > 0f
                    && creature.IsTargetable && creature.SpeciesId != GameIds.Boss && IsCatchable(creature)
                    && creature.WeightGrams <= cargo.CapacityGrams - cargo.UsedGrams)
                {
                    best = creature;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public bool Hunt(ICreature prey)
        {
            var id = prey.Id;
            var specimens = _game.Gear.Cargo.Specimens.Count;
            var end = _game.Seconds + LimitSeconds;
            var slot = _pilot.SlotOf(GameIds.PlasmaTether);
            var step = 0;
            while (_pilot.IsOut && _game.Seconds < end && _game.Creatures.TryGet(id, out prey) && prey.Hp > 0f)
            {
                var belt = _game.Gear.Belt;
                var offset = prey.Position - _pilot.Position;
                var command = new PlayerCommand
                {
                    IsAiming = true,
                    AimPoint = prey.Position,
                    Move = offset.magnitude > 5.5f ? offset.normalized : offset.magnitude < 3f ? -offset.normalized * 0.6f : Vector2.zero,
                    Slot = belt.ActiveIndex == slot - 1 ? 0 : slot
                };
                // Holding keeps the beam; without one every shot is a new press.
                command.FireHeld = belt.IsBeamActive || (offset.magnitude < 6.5f && belt.CooldownRatio <= 0f && step % 2 == 0);
                step++;
                _pilot.Step(command);
            }
            var isCaught = _pilot.IsOut && _game.Gear.Cargo.Specimens.Count > specimens;
            _log.Note(isCaught ? "caught " + id : "lost " + id);
            return isCaught;
        }

        private bool IsCatchable(ICreature creature)
        {
            var tether = _game.Content.Weapon(GameIds.PlasmaTether, Mathf.Max(1, _game.Equipment.LevelOf(GameIds.PlasmaTether)));
            return _game.Content.Creatures.TryGet(creature.SpeciesId, out var species)
                && species.Capture != null && species.Capture.MinTier <= tether.CaptureTier;
        }
    }
}
