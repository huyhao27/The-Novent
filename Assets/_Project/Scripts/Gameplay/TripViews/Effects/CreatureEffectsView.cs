using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Attacks, wounds and deaths of Driftlife.</summary>
    public sealed class CreatureEffectsView : TripView
    {
        private const int WorstWound = 2;

        private readonly LiveViews<string, State> _states;

        public CreatureEffectsView(TripViewKit kit)
            : base(kit)
        {
            _states = new LiveViews<string, State>(_ => new State { Attack = new AttackEffects(kit) }, _ => { });
            EventBus<CreatureDiedEvent>.Subscribe(HandleDied);
            EventBus<CreatureBumpedEvent>.Subscribe(HandleBumped);
        }

        /// <summary>0 = fine, 1 = wounded, 2 = bleeding.</summary>
        public static int WoundOf(float hp, float maxHp, CreatureSlowDef limits)
        {
            var left = maxHp > 0f ? hp / maxHp : 1f;
            return left < limits.HpLowRatio ? WorstWound : left < limits.HpMidRatio ? 1 : 0;
        }

        public override void Refresh(in TripFrame frame)
        {
            _states.Begin();
            var creatures = Kit.Game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var creature = creatures[i];
                if (!creature.Id.StartsWith(GameIds.Boss, StringComparison.Ordinal) &&
                    frame.Window.Contains(creature.Position, creature.HitRadius))
                {
                    Play(creature, _states.Use(creature.Id), frame);
                }
            }

            _states.End();
        }

        public override void Dispose()
        {
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleDied);
            EventBus<CreatureBumpedEvent>.Unsubscribe(HandleBumped);
        }

        protected override void OnLeave()
        {
            _states.Clear();
        }

        private void Play(ICreature creature, State state, in TripFrame frame)
        {
            var body = Vector2.LerpUnclamped(creature.PreviousPosition, creature.Position, frame.Alpha)
                .ToWorld(Kit.Settings.Motion.CreatureHeight + creature.HitRadius);
            state.Attack.Play(creature.SpeciesId, creature.Attack, body, creature.HitRadius, frame, true);
            if (!Kit.Game.Content.Creatures.TryGet(creature.SpeciesId, out var definition))
            {
                return;
            }

            var wound = WoundOf(creature.Hp, creature.MaxHp, definition.Slow);
            if (state.IsKnown && wound > state.Wound)
            {
                Kit.Vfx.Emit(VfxEvents.Wound, creature.SpeciesId, null, body);
            }

            state.IsKnown = true;
            state.Wound = wound;
            if (wound == WorstWound)
            {
                Kit.Vfx.Sustain(VfxEvents.Bleed, creature.SpeciesId, null, body, body, frame.DeltaTime, VfxArgs.Default);
            }
        }

        private void HandleDied(CreatureDiedEvent e)
        {
            if (Scene == null || e.CreatureId.StartsWith(GameIds.Boss, StringComparison.Ordinal))
            {
                return;
            }

            var effects = Kit.Settings.Effects;
            var place = e.Position.ToWorld(Kit.Settings.Motion.CreatureHeight);
            if (!Kit.Effects.TryPlay(effects.CreatureDied, place, Vector2.zero, effects.Seconds))
            {
                Kit.Vfx.Emit(VfxEvents.CreatureDied, e.Remains.SpeciesId, null, place);
            }
        }

        // The rows throw their chips back along the way from the first point to the second.
        private void HandleBumped(CreatureBumpedEvent e)
        {
            if (Scene != null)
            {
                var place = e.Position.ToWorld(Kit.Settings.Motion.CreatureHeight);
                Kit.Vfx.Emit(VfxEvents.CreatureBump, e.SpeciesId, null, place - e.Direction.ToWorld(), place, VfxArgs.Default);
            }
        }

        private sealed class State
        {
            public AttackEffects Attack;
            public bool IsKnown;
            public int Wound;
        }
    }
}
