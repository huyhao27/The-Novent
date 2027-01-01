using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// What Driftlife and Scrapmaw let the crew hear: noticing someone, winding up an attack, being hit. Read
    /// from their state, which every machine has.
    /// </summary>
    public sealed class CreatureSounds : IDisposable
    {
        private const int BossVoice = 4;
        private const string AreaAttack = "Area";
        private const string ConeAttack = "Cone";

        // Order of the variants of the alert and hit sounds.
        private static readonly string[] s_species = { "DL-G01", "DL-G02", "DL-G04", "DL-G05", GameIds.Boss };
        private const int Krill = 2;
        private const int Eel = 3;

        private readonly SoundWorld _world;
        private readonly ISounds _sounds;
        private readonly CueSettings _settings;
        private readonly Dictionary<string, CreatureMood> _moods = new();
        private readonly double[] _alertAt = new double[5];

        private double _now;
        private IBoss _boss;
        private bool _wasFighting;
        private bool _wasDischarging;
        private int _anchorsLeft;
        private int? _impactSequence;

        public CreatureSounds(SoundWorld world, ISounds sounds, CueSettings settings)
        {
            _world = world;
            _sounds = sounds;
            _settings = settings;
            Array.Fill(_alertAt, double.NegativeInfinity);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
            EventBus<CreatureDiedEvent>.Subscribe(HandleDied);
            EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        }

        public void Dispose()
        {
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleDied);
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        }

        public void Step(float deltaTime)
        {
            var isHeard = _world.IsFlying && !_world.IsPaused && _world.Creatures != null;
            var boss = isHeard ? _world.Creatures.Boss : null;
            _sounds.Loop(SoundIds.CoreExposeLoop, boss != null && boss.IsCoreOpen ? 1f : 0f);
            if (!isHeard)
            {
                return;
            }
            _now += deltaTime;
            var creatures = _world.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                Listen(creatures[i]);
            }
            ListenToBoss(boss);
        }

        /// <summary>Hunting someone, or about to.</summary>
        public static bool IsHunting(CreatureMood mood)
        {
            return mood is CreatureMood.Alert or CreatureMood.Chasing or CreatureMood.Telegraphing
                or CreatureMood.Attacking or CreatureMood.Recovering;
        }

        /// <summary>Variant of the warning sound: one per attack of the chapter.</summary>
        private static int AttackVariant(int species, string type)
        {
            return species switch
            {
                BossVoice => type == ConeAttack ? 3 : 4,
                Eel => type == AreaAttack ? 2 : 1,
                Krill => 0,
                _ => -1
            };
        }

        private void Listen(ICreature creature)
        {
            var species = Array.IndexOf(s_species, creature.SpeciesId);
            if (species < 0)
            {
                return;
            }
            var mood = creature.Mood;
            var last = _moods.TryGetValue(creature.Id, out var known) ? known : CreatureMood.Calm;
            if (mood == last)
            {
                return;
            }
            _moods[creature.Id] = mood;
            var isRoused = IsHunting(mood) || mood == CreatureMood.Fleeing;
            if (species != BossVoice && last == CreatureMood.Calm && isRoused
                && _now - _alertAt[species] >= _settings.AlertGapSeconds)
            {
                _alertAt[species] = _now;
                _sounds.Play(SoundIds.EnemyAlert, species);
            }
            if (mood == CreatureMood.Telegraphing)
            {
                var attack = AttackVariant(species, creature.Attack?.Type);
                if (attack >= 0)
                {
                    _sounds.Play(SoundIds.EnemyTelegraph, attack);
                }
            }
            else if (mood == CreatureMood.Stasis && species != BossVoice)
            {
                _sounds.Play(SoundIds.Stun);
            }
        }

        private void ListenToBoss(IBoss boss)
        {
            if (boss == null)
            {
                _boss = null;
                _impactSequence = null;
                return;
            }
            var isDischarging = boss.RoomCoreAttack.HasValue && !boss.RoomCoreAttack.Value.IsActive;
            if (boss == _boss)
            {
                if (boss.LastImpact is { } impact && impact.Sequence != _impactSequence && !impact.IsPillar
                    && _world.Flyer is { } listener && UnityEngine.Vector2.Distance(listener.Position, impact.Point) <= 14f)
                {
                    _sounds.Play(SoundIds.DoorThumping);
                }
                if (boss.IsFighting && !_wasFighting)
                {
                    _sounds.Play(SoundIds.EnemyAlert, BossVoice);
                }
                if (boss.AnchorsLeft < _anchorsLeft)
                {
                    _sounds.Play(SoundIds.AnchorBreak);
                    if (boss.AnchorsLeft == 0)
                    {
                        _sounds.Play(SoundIds.BossPhase);
                    }
                }
                if (isDischarging && !_wasDischarging)
                {
                    _sounds.Play(SoundIds.CoreDischarge);
                }
            }
            _impactSequence = boss.LastImpact?.Sequence;
            _boss = boss;
            _wasFighting = boss.IsFighting;
            _wasDischarging = isDischarging;
            _anchorsLeft = boss.AnchorsLeft;
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _moods.Clear();
            _boss = null;
        }

        private void HandleHit(CreatureHitEvent e)
        {
            // The last hit is the death's sound.
            if (!_world.IsFlying || !(e.Amount > 0f) || _world.Creatures == null
                || !_world.Creatures.TryGet(e.CreatureId, out var creature) || creature.Hp <= 0f)
            {
                return;
            }
            var species = Array.IndexOf(s_species, creature.SpeciesId);
            if (species == BossVoice && creature.Id != GameIds.Boss)
            {
                _sounds.Play(SoundIds.AnchorCrack);
            }
            else if (species >= 0)
            {
                _sounds.Play(SoundIds.EnemyHit, species);
            }
        }

        private void HandleDied(CreatureDiedEvent e)
        {
            if (_world.IsFlying && e.Remains.SpeciesId != GameIds.Boss)
            {
                _sounds.Play(SoundIds.EnemyDefeated);
            }
        }

        private void HandleBossDefeated(BossDefeatedEvent e)
        {
            if (_world.IsFlying)
            {
                _sounds.Play(SoundIds.CoreBreak);
            }
        }
    }
}
