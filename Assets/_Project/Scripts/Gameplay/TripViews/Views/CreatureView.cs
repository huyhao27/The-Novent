using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Driftlife and the outlines of their attacks. The boss has its own view.</summary>
    public sealed class CreatureView : TripView
    {
        private const string AreaAttack = "Area";
        private const int ShadeSalt = 1;
        private const float BeatSpread = 130f;

        private readonly LiveViews<string, Animal> _animals;
        private readonly AttackPainter _attacks;

        public CreatureView(TripViewKit kit)
            : base(kit)
        {
            _attacks = new AttackPainter(kit);
            _animals = new LiveViews<string, Animal>(Create, animal =>
            {
                animal.Shader.Apply(animal.Sprite, Vector3.zero, 0f, 0f);
                kit.Sprites.Return(animal.Sprite);
            });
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
                    DrawCue(creature, attack, frame);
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
            var hasJoints = animal.HasJoints && creature.Mood != CreatureMood.Dead;
            var step = Kit.Vfx.IsHolding ? 0f : frame.DeltaTime;
            var pace = CreatureFlourish.Pace(creature.Hp, creature.MaxHp, Kit.Settings.Flourish.WeakPace);
            animal.Time += step * pace / (isFrozen ? floats.StasisPeriod : 1f);
            animal.FlashLeft -= frame.DeltaTime;
            animal.ShiftLeft -= step;
            animal.SinceHit += step;
            animal.SincePose += step;
            animal.IsRight = CreatureLook.FacesRight(creature.Facing, animal.IsRight, motion.FlipDeadZone);

            var pose = floats.Pose(creature.SpeciesId, creature.Id, position, animal.Time, isFrozen);
            Kit.ShadowHeights[creature.Id] = pose.Height;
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

            var state = StateOf(creature, animal);
            if (state != animal.State)
            {
                // The first picture is not a change of pose.
                animal.SincePose = animal.State == null ? float.PositiveInfinity : 0f;
                animal.State = state;
            }

            var posture = PostureOf(creature, position, animal, isFrozen, hasJoints, step * pace, frame);
            var side = animal.IsRight ? 1f : -1f;
            tilt += posture.Tilt * side + animal.Bank * floats.Bank(creature.SpeciesId);
            var scale = animal.Scale;
            if (!hasJoints && !isFrozen && !Kit.Comfort.IsMotionReduced)
            {
                scale *= CreatureFlourish.Pop(animal.SincePose, Kit.Settings.Flourish);
            }

            var sprite = animal.Sprite;
            sprite.SetFlip(animal.IsRight == motion.CreatureArtFacesLeft);
            posture.ApplyStretch(sprite, scale);
            sprite.SetPosition(posture.MovePlane(position), posture.MoveHeight(motion.CreatureHeight + pose.Height));
            var isJointed = hasJoints && sprite.ShowJoints(creature.SpeciesId, creature.Mood, frame.Time,
                animal.SinceHit, animal.PhaseOffset, Kit.Comfort.IsMotionReduced, frame.Window);
            if (!isJointed)
            {
                sprite.Show(creature.SpeciesId, state);
            }
            sprite.SetTilt(tilt);
            sprite.SetTint(animal.Tint);
            var flourish = Kit.Settings.Flourish;
            var flash = Mathf.Clamp01(animal.FlashLeft / motion.HitFlashSeconds);
            var wave = isJointed || isFrozen || Kit.Comfort.IsMotionReduced
                ? Vector3.zero
                : CreatureFlourish.Wave(creature.SpeciesId, animal.Beat, flourish);
            animal.Shader.Apply(sprite, wave, flourish.HitWhite * flash, flourish.HitRim * flash);
            if (Kit.ActorShadows.IsOn && Kit.Comfort.HasLights && creature.Mood != CreatureMood.Dead &&
                (creature.SpeciesId == "DL-G02" || creature.SpeciesId == "DL-G05"))
            {
                Kit.ActorShadows.Add(creature.Id, sprite.Root, null, position,
                    posture.MoveHeight(motion.CreatureHeight + pose.Height), creature.HitRadius,
                    (position - Kit.LocalPosition).sqrMagnitude);
            }

            if (Kit.IsNight)
            {
                Kit.Shapes.AddGlow(position.ToWorld(motion.CreatureHeight),
                    creature.HitRadius * Kit.Settings.Night.CreatureGlow, Kit.Settings.Night.CreatureGlowColor);
            }
        }

        private Posture PostureOf(
            ICreature creature, Vector2 position, Animal animal, bool isFrozen, bool hasJoints, float step, in TripFrame frame)
        {
            var settings = Kit.Settings.Flourish;
            var posture = Posture.Rest;
            var facing = creature.Facing;
            if (isFrozen || Kit.Comfort.IsMotionReduced)
            {
                animal.Bank = 0f;
                animal.LastFacing = facing;
                return posture;
            }

            var isHurried = creature.Mood == CreatureMood.Fleeing || creature.Mood == CreatureMood.Attacking;
            animal.Beat += step * (isHurried ? settings.HurryRate : 1f);
            animal.Bank = CreatureFlourish.Bank(animal.Bank, animal.LastFacing, facing, frame.DeltaTime, settings);
            animal.LastFacing = facing;
            var wingSquash = hasJoints ? 0f : Kit.Floats.WingSquash(creature.SpeciesId);
            CreatureFlourish.Swim(ref posture, animal.Style, animal.Beat, wingSquash);
            if (creature.Mood == CreatureMood.Telegraphing)
            {
                posture.Shift.x += Mathf.Sin(settings.WarnShakeRate * frame.Time) * settings.WarnShake;
            }

            if (creature.Mood == CreatureMood.Struggling)
            {
                CreatureFlourish.Struggle(ref posture, IsoView.ToScreen(Kit.LocalPosition - position), frame.Time, settings);
            }

            CreatureFlourish.Recoil(ref posture, animal.SinceHit, frame.Time, settings);
            return posture;
        }

        // The attack shape lies on the floor; the ring tells which animal it belongs to.
        private void DrawCue(ICreature creature, in AttackView attack, in TripFrame frame)
        {
            var position = Vector2.LerpUnclamped(creature.PreviousPosition, creature.Position, frame.Alpha);
            if (creature.Mood != CreatureMood.Recovering && frame.Window.Contains(position))
            {
                var settings = Kit.Settings.Flourish;
                Kit.Shapes.AddTopRing(position, creature.HitRadius, settings.CueRingWidth,
                    CreatureFlourish.IsWide(attack, settings.WideConeLength) ? settings.WideCue : settings.NarrowCue);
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
            var flourish = Kit.Settings.Flourish;
            var dark = StableHash.Share(StableHash.Seed(id), 0, ShadeSalt) * flourish.ShadeSpread;
            var sprite = Kit.Sprites.Rent();
            var phaseOffset = StableHash.Share(id);
            return new Animal
            {
                Sprite = sprite,
                Style = CreatureFlourish.StyleOf(flourish.Swimmers, creature?.SpeciesId),
                // Two of a kind never beat together.
                Beat = phaseOffset * BeatSpread,
                PhaseOffset = phaseOffset,
                Tint = Color.Lerp(Color.white, flourish.Shade, dark),
                LastFacing = creature?.Facing ?? Vector2.zero,
                SinceHit = float.PositiveInfinity,
                Scale = CreatureLook.ScaleOf(id, Kit.Settings.Motion.CreatureSizeSpread),
                HasAreaArt = hasAreaArt,
                HasJoints = creature != null && sprite.HasJoints(creature.SpeciesId)
            };
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (_animals.TryGet(e.CreatureId, out var animal))
            {
                animal.FlashLeft = Kit.Settings.Motion.HitFlashSeconds;
                animal.SinceHit = 0f;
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
            public readonly BodyShader Shader = new();
            public ISpriteView Sprite;
            public SwimStyle Style;
            public Color Tint;
            public string State;
            public float Scale;
            public bool HasAreaArt;
            public bool HasJoints;
            public bool IsRight;
            public float Time;
            public float Beat;
            public float PhaseOffset;
            public float Bank;
            public Vector2 LastFacing;
            public float SinceHit;
            public float SincePose;
            public float FlashLeft;
            public float ShiftLeft;
            public Vector2 ShiftDirection;
        }
    }
}
