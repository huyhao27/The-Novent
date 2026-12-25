using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Driftlife and the outlines of their attacks. The boss has its own view.</summary>
    public sealed class CreatureView : TripView
    {
        private const string AreaAttack = "Area";

        private readonly LiveViews<string, Animal> _animals;
        private readonly AttackPainter _attacks;

        public CreatureView(TripViewKit kit)
            : base(kit)
        {
            _attacks = new AttackPainter(kit);
            _animals = new LiveViews<string, Animal>(Create, animal => kit.Sprites.Return(animal.Sprite));
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
        }

        public override void Refresh(in TripFrame frame)
        {
            _animals.Begin();
            var creatures = Kit.Game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var creature = creatures[i];
                if (creature.Id.StartsWith(GameIds.Boss, StringComparison.Ordinal))
                {
                    continue;
                }
                if (creature.Attack is { } attack)
                {
                    _attacks.Draw(attack, frame.Time);
                }
                var position = Vector2.LerpUnclamped(creature.PreviousPosition, creature.Position, frame.Alpha);
                if (frame.Window.Contains(position))
                {
                    Draw(creature, position, _animals.Use(creature.Id), frame);
                }
            }
            _animals.End();
        }

        public override void Dispose()
        {
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
        }

        protected override void OnLeave()
        {
            _animals.Clear();
        }

        private void Draw(ICreature creature, Vector2 position, Animal animal, in TripFrame frame)
        {
            var motion = Kit.Settings.Motion;
            var floats = Kit.Floats;
            var isFrozen = creature.Mood == CreatureMood.Stasis;
            var step = Kit.Vfx.IsHolding ? 0f : frame.DeltaTime;
            animal.Time += step / (isFrozen ? floats.StasisPeriod : 1f);
            animal.FlashLeft -= frame.DeltaTime;
            animal.ShiftLeft -= step;
            animal.IsRight = CreatureLook.FacesRight(creature.Facing, animal.IsRight, motion.FlipDeadZone);

            var pose = floats.Pose(creature.SpeciesId, creature.Id, position, animal.Time, isFrozen);
            var tilt = pose.Tilt;
            if (!isFrozen)
            {
                tilt += CreatureLook.HeadingTilt(
                    creature.Facing, animal.IsRight, floats.HeadingTilt(creature.SpeciesId), motion.MaxHeadingTilt);
            }
            if (animal.ShiftLeft > 0f)
            {
                position += animal.ShiftDirection * (floats.HitShift(creature.SpeciesId) * animal.ShiftLeft / floats.HitShiftSeconds);
            }

            var sprite = animal.Sprite;
            sprite.SetFlip(animal.IsRight == motion.CreatureArtFacesLeft);
            sprite.Show(creature.SpeciesId, StateOf(creature, animal));
            sprite.SetScale(animal.Scale);
            sprite.SetTilt(tilt);
            sprite.SetTint(animal.FlashLeft > 0f ? motion.HitFlash : Color.white);
            sprite.SetPosition(position, motion.CreatureHeight + pose.Height);
            if (Kit.IsNight)
            {
                Kit.Shapes.AddGlow(position.ToWorld(motion.CreatureHeight),
                    creature.HitRadius * Kit.Settings.Night.CreatureGlow, Kit.Settings.Night.CreatureGlowColor);
            }
        }

        private static string StateOf(ICreature creature, Animal animal)
        {
            return animal.HasAreaArt && creature.Attack is { Type: AreaAttack }
                ? VisualStates.Attack2
                : VisualStates.OfMood(creature.Mood);
        }

        private Animal Create(string id)
        {
            var hasAreaArt = Kit.Game.Creatures.TryGet(id, out var creature) &&
                Kit.HasStateArt(creature.SpeciesId, VisualStates.Attack2);
            return new Animal
            {
                Sprite = Kit.Sprites.Rent(),
                Scale = CreatureLook.ScaleOf(id, Kit.Settings.Motion.CreatureSizeSpread),
                HasAreaArt = hasAreaArt
            };
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (_animals.TryGet(e.CreatureId, out var animal))
            {
                animal.FlashLeft = Kit.Settings.Motion.HitFlashSeconds;
            }
        }

        private void HandleFired(ToolFiredEvent e)
        {
            if (e.HitId != null && _animals.TryGet(e.HitId, out var animal))
            {
                animal.ShiftLeft = Kit.Floats.HitShiftSeconds;
                animal.ShiftDirection = e.Direction;
            }
        }

        private sealed class Animal
        {
            public ISpriteView Sprite;
            public float Scale;
            public bool HasAreaArt;
            public bool IsRight;
            public float Time;
            public float FlashLeft;
            public float ShiftLeft;
            public Vector2 ShiftDirection;
        }
    }
}
