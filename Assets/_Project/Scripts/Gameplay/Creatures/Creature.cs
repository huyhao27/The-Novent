using Novent.Core.Events;
using Novent.Core.Rng;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>One living Driftlife. Its species decides what it does; this holds its state for the trip.</summary>
    public sealed class Creature : ICreature
    {
        private readonly CreatureStruggle _struggle;
        private float _hitSeconds;
        private float _heldSeconds;
        private float _wakeSeconds;
        private Vector2 _stasisDrift;

        public Creature(string id, string sceneId, CreatureGroup group, CreatureBody body, int weightGrams, SeededRandom random, CreaturesSettings settings)
        {
            Id = id;
            SceneId = sceneId;
            Group = group;
            Body = body;
            WeightGrams = weightGrams;
            Random = random;
            MaxHp = Species.Definition.Stats.MaxHp;
            Hp = MaxHp;
            Attacks = new AttackKit(Species.Definition.Attacks);
            Awareness = new CreatureAwareness(Species, body);
            Motor = new CreatureMotor(body, Species.Definition.Movement, settings, random.Chance(0.5f));
            Roaming = new CreatureRoaming(body.Position, new Vector2(random.Value01() - 0.5f, random.Value01() - 0.5f));
            _struggle = new CreatureStruggle(this);
        }

        public string Id { get; }

        public string SceneId { get; }

        public CreatureGroup Group { get; }

        public CreatureSpecies Species => Group.Species;

        public CreatureBody Body { get; }

        public CreatureMotor Motor { get; }

        public CreatureAwareness Awareness { get; }

        public CreatureRoaming Roaming { get; }

        public AttackKit Attacks { get; }

        public SeededRandom Random { get; }

        public string SpeciesId => Species.Definition.Id;

        public Vector2 Position => Body.Position;

        public Vector2 PreviousPosition => Body.PreviousPosition;

        public Vector2 Facing => Body.Facing;

        public float HitRadius => Species.Definition.Stats.HitboxRadius;

        public float Hp { get; private set; }

        public float MaxHp { get; }

        public int WeightGrams { get; }

        public float StasisRemaining { get; private set; }

        public bool IsTargetable => !IsGone;

        /// <summary>Killed or captured.</summary>
        public bool IsGone { get; private set; }

        public AttackView? Attack => Attacks.Run.ToView(Body);

        public CreatureMode Mode { get; private set; }

        public bool IsPursuing => Mode is CreatureMode.Alert or CreatureMode.Chasing;

        /// <summary>Seconds left in a mode that ends by itself.</summary>
        public float ModeSeconds { get; private set; }

        public PlayerId? Holder { get; private set; }

        /// <summary>In stasis or shaking it off.</summary>
        public bool IsStunned => StasisRemaining > 0f || _wakeSeconds > 0f;

        /// <summary>Able to act on its own.</summary>
        public bool IsFree => !IsGone && !IsStunned && !Holder.HasValue;

        /// <summary>Calm and far from every player: it is not stepped until someone comes near or it is disturbed.</summary>
        public bool IsAsleep { get; private set; }

        internal bool IsCaptureLessonTarget { get; set; }

        public bool CanBePushed => !IsCaptureLessonTarget && !IsAsleep && !IsStunned && !Attacks.Run.IsRunning;

        /// <summary>Swimming in formation behind this one; null = on its own.</summary>
        public Creature Leader { get; private set; }

        /// <summary>1-based place behind the leader.</summary>
        public int Rank { get; private set; }

        public CreatureMood Mood
        {
            get
            {
                if (IsGone)
                {
                    return CreatureMood.Dead;
                }
                // First, so other players see it is taken even when it is also in stasis.
                if (Holder.HasValue)
                {
                    return CreatureMood.Struggling;
                }
                if (IsStunned)
                {
                    return CreatureMood.Stasis;
                }
                return Attacks.Run.Phase switch
                {
                    AttackPhase.Telegraph => CreatureMood.Telegraphing,
                    AttackPhase.Active => CreatureMood.Attacking,
                    AttackPhase.Recovery => CreatureMood.Recovering,
                    _ => MoodOf(Mode)
                };
            }
        }

        public void SetMode(CreatureMode mode, float seconds = 0f)
        {
            if (Mode != mode)
            {
                Motor.Restart();
            }
            Mode = mode;
            ModeSeconds = seconds;
        }

        public void Follow(Creature leader, int rank)
        {
            Leader = leader;
            Rank = rank;
        }

        /// <summary>Returns the HP really lost.</summary>
        public float TakeDamage(float amount)
        {
            var before = Hp;
            Hp = Mathf.Max(0f, Hp - amount);
            // A new hit restarts the slow-down; hits do not add up.
            _hitSeconds = Species.Definition.Slow.HitRecoverSeconds;
            return before - Hp;
        }

        public void Stun(float seconds)
        {
            var stasis = Species.Definition.Stasis;
            Attacks.End();
            StasisRemaining = seconds * stasis.DurationMultiplier;
            _wakeSeconds = stasis.WakeSeconds;
            var angle = Random.Range(0f, Mathf.PI * 2f);
            _stasisDrift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * stasis.DriftSpeed;
        }

        public void Hold(PlayerId holder)
        {
            Holder = holder;
            _heldSeconds = 0f;
            Motor.Restart();
            // A caught animal starts nothing new; a rush already under way runs out.
            if (Attacks.Run.Phase == AttackPhase.Telegraph)
            {
                Attacks.End();
            }
        }

        public void Release()
        {
            Holder = null;
            Motor.Restart();
        }

        /// <summary>It left the map: dead or in someone's Cargo.</summary>
        public void Leave()
        {
            Attacks.End();
            Holder = null;
            IsGone = true;
        }

        public void UpdateSleep(CreatureContext context)
        {
            IsAsleep = Mode == CreatureMode.Calm && IsFree && !Attacks.Run.IsRunning
                && !context.Targets.IsAnyoneNear(Body.Position, context.Settings.SleepDistance);
        }

        public void Step(CreatureContext context, float deltaTime)
        {
            _hitSeconds = StepTimer.CountDown(_hitSeconds, deltaTime);
            Motor.SetSlow(SlowFactor());
            Attacks.CountDown(deltaTime);
            Awareness.UpdateTarget(context.Targets, deltaTime);
            if (StasisRemaining > 0f)
            {
                StasisRemaining = StepTimer.CountDown(StasisRemaining, deltaTime);
                Body.Slide(context.Geometry, _stasisDrift * deltaTime, deltaTime);
            }
            else if (_wakeSeconds > 0f)
            {
                WakeUp(context, deltaTime);
            }
            else if (Attacks.Run.IsRunning)
            {
                StepAttack(context, deltaTime);
            }
            else if (Holder.HasValue)
            {
                Struggle(context, deltaTime);
            }
            else
            {
                ModeSeconds = StepTimer.CountDown(ModeSeconds, deltaTime);
                if (IsCaptureLessonTarget)
                {
                    Body.Stop();
                }
                else
                {
                    Species.Think(this, context, deltaTime);
                }
            }

            if (Group.Confinement.HasValue)
            {
                Body.ClampInside(Group.Confinement.Value);
            }
        }

        private void StepAttack(CreatureContext context, float deltaTime)
        {
            var run = Attacks.Run;
            var wasRushing = run.Phase == AttackPhase.Active;
            if (!context.Attacks.Step(run, Body, context.Geometry, Awareness.Target, Id, deltaTime))
            {
                Attacks.End();
                return;
            }
            var stun = Species.Definition.Movement.WallStunSeconds;
            if (!wasRushing || !run.IsBlocked || stun <= 0f)
            {
                return;
            }
            Body.Stop();
            run.EnterPhase(AttackPhase.Recovery);
            run.RecoverySeconds += stun;
            EventBus<CreatureBumpedEvent>.Publish(
                new CreatureBumpedEvent(Id, SpeciesId, Position + run.Direction * Body.Radius, run.Direction));
        }

        private void Struggle(CreatureContext context, float deltaTime)
        {
            var holder = context.Targets.Of(Holder.Value);
            if (holder == null)
            {
                // The holder dropped out of the game, so nobody is left to let go of it (E15).
                Release();
                SetMode(CreatureMode.Calm);
                return;
            }
            _heldSeconds += deltaTime;
            _struggle.Step(holder, context, deltaTime);
        }

        private void WakeUp(CreatureContext context, float deltaTime)
        {
            Body.Stop();
            _wakeSeconds = StepTimer.CountDown(_wakeSeconds, deltaTime);
            if (_wakeSeconds <= 0f && !Holder.HasValue)
            {
                Species.ReactToHarm(this, null, context);
            }
        }

        // CreatureSlow.csv: a fresh hit, low HP and the beam multiply, down to a floor.
        private float SlowFactor()
        {
            var slow = Species.Definition.Slow;
            var factor = slow.HitRecoverSeconds > 0f ? 1f - (1f - slow.HitFactor) * (_hitSeconds / slow.HitRecoverSeconds) : 1f;
            var health = Hp / MaxHp;
            if (health < slow.HpLowRatio)
            {
                factor *= slow.HpLowFactor;
            }
            else if (health < slow.HpMidRatio)
            {
                factor *= slow.HpMidFactor;
            }
            if (Holder.HasValue)
            {
                // The host knows how long the beam holds, not the holder's exact progress; they differ only while the aim slips.
                var capture = Species.Definition.Capture;
                var progress = capture.Seconds > 0f ? Mathf.Clamp01(_heldSeconds / capture.Seconds) : 1f;
                factor *= Mathf.Lerp(capture.MoveSpeedMultiplier, slow.HeldEndFactor, progress);
            }
            return Mathf.Max(slow.MinFactor, factor);
        }

        private static CreatureMood MoodOf(CreatureMode mode)
        {
            return mode switch
            {
                CreatureMode.Alert => CreatureMood.Alert,
                CreatureMode.Chasing => CreatureMood.Chasing,
                CreatureMode.Fleeing => CreatureMood.Fleeing,
                _ => CreatureMood.Calm
            };
        }
    }
}
