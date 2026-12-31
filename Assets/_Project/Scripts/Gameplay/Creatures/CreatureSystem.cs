using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Rng;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Driftlife and the boss of the running trip. Every machine builds the same animals from the seed;
    /// only the host steps them and applies damage, stasis and capture.
    /// </summary>
    public sealed class CreatureSystem : ICreatures, ISimulationSystem, ITripParticipant
    {
        private const string RandomStream = "creatures";
        private const string ScalingTable = "CombatScalingProfile";
        private const string BossHpScaleField = "BossHPScale";

        private readonly IContentDatabase _content;
        private readonly IStory _story;
        private readonly Func<INetSession> _session;
        private readonly CreaturesSettings _settings;
        private readonly FlyerTargets _targets;
        private readonly AttackRunner _attacks;
        private readonly CreatureSpawner _spawner;
        private readonly Dictionary<string, CreatureSpace> _spaces = new();
        private TripContext _trip;
        private SeededRandom _random;
        private CreatureSpace _current;
        private bool _wasFightingAtTripEnd;

        internal int BossLosses { get; private set; }

        // Replaced instead of edited: a tool may be reading the list when its own shot removes a creature.
        private List<ICreature> _active = new();

        /// <param name="session">Read on every use: hosting and joining replace the session.</param>
        public CreatureSystem(IContentDatabase content, IFlyers flyers, IStory story, Func<INetSession> session, CreaturesSettings settings, BehaviorRegistry behaviors)
        {
            _content = content;
            _story = story;
            _session = session;
            _settings = settings;
            _targets = new FlyerTargets(flyers);
            _attacks = new AttackRunner(new FlyerStriker(flyers));
            _spawner = new CreatureSpawner(new SpeciesCatalog(content, behaviors), settings);
        }

        public IReadOnlyList<ICreature> Active => _active;

        public IBoss Boss => _current?.Boss == null || _current.Boss.IsDefeated ? null : _current.Boss;

        public int Order => SimulationOrder.Creatures;

        public bool IsRunning => _current != null && _session().IsHost;

        public bool TryGet(string id, out ICreature creature)
        {
            for (var i = 0; i < _active.Count; i++)
            {
                if (_active[i].Id == id)
                {
                    creature = _active[i];
                    return true;
                }
            }
            creature = null;
            return false;
        }

        public void BeginTrip(TripContext trip)
        {
            _trip = trip;
            _wasFightingAtTripEnd = false;
            _random = new SeededRandom(unchecked((int)trip.Seed)).Fork(RandomStream);
            _spaces.Clear();
            _current = null;
            RefreshActive();
        }

        public void EnterScene(MapScene scene)
        {
            _current?.ReleaseAll();
            if (!_spaces.TryGetValue(scene.Id, out _current))
            {
                _current = Populate(scene);
                _spaces.Add(scene.Id, _current);
            }
            RefreshActive();
        }

        public void EndTrip()
        {
            _wasFightingAtTripEnd = false;
            foreach (var space in _spaces.Values)
            {
                _wasFightingAtTripEnd |= space.Boss?.IsFighting == true;
            }
            _trip = null;
            _spaces.Clear();
            _current = null;
            RefreshActive();
        }

        public void RecordTripOutcome(TripOutcome outcome)
        {
            if (_session().IsHost && _wasFightingAtTripEnd && outcome == TripOutcome.OutOfOxygen)
            {
                BossLosses++;
            }
            _wasFightingAtTripEnd = false;
        }

        internal BossRetrySaveData CaptureBossRetries() => new() { Losses = BossLosses };

        internal void RestoreBossRetries(BossRetrySaveData data)
        {
            BossLosses = data?.Losses ?? 0;
            _wasFightingAtTripEnd = false;
        }

        public void Step(float deltaTime)
        {
            _current.Step(deltaTime);
            foreach (var space in _spaces.Values)
            {
                space.Boss?.Step(deltaTime, space == _current);
            }
            _current.KeepGroupsApart();
        }

        public void Damage(PlayerId player, string creatureId, float amount, string toolId)
        {
            // Written so that NaN from a broken client is refused as well.
            if (_current == null || !(amount > 0f) || TryDamageBoss(creatureId, amount, toolId))
            {
                return;
            }
            var creature = _current.Find(creatureId);
            if (creature == null)
            {
                return;
            }
            var dealt = creature.TakeDamage(amount);
            EventBus<CreatureHitEvent>.Publish(new CreatureHitEvent(creatureId, dealt, creature.Position));
            if (creature.Hp > 0f)
            {
                creature.Species.ReactToHarm(creature, _targets.Of(player), _current.Context);
                return;
            }

            creature.Leave();
            // Before it leaves its group: the others react to the death.
            creature.Species.ReactToHarm(creature, _targets.Of(player), _current.Context);
            Remove(creature);
            EventBus<CreatureDiedEvent>.Publish(
                new CreatureDiedEvent(creatureId, SpecimenOf(creature, isLive: false, stars: 0), creature.Position));
        }

        /// <param name="seconds">The gun's own duration; the species' multiplier is applied here.</param>
        public void Stun(string creatureId, float seconds)
        {
            var creature = _current?.Find(creatureId);
            if (creature != null && seconds > 0f && !creature.Species.Definition.Stasis.IsImmune)
            {
                creature.Stun(seconds);
            }
        }

        /// <summary>The first player to hold it keeps it (E5).</summary>
        public void Hold(PlayerId player, string creatureId)
        {
            var creature = _current?.Find(creatureId);
            if (creature != null && !creature.Holder.HasValue)
            {
                creature.Hold(player);
                creature.Species.ReactToHarm(creature, _targets.Of(player), _current.Context);
            }
        }

        public void Release(PlayerId player, string creatureId)
        {
            var creature = _current?.Find(creatureId);
            if (creature != null && creature.Holder == player)
            {
                creature.Release();
                creature.SetMode(CreatureMode.Calm);
                creature.Species.ReactToHarm(creature, _targets.Of(player), _current.Context);
            }
        }

        public void Capture(PlayerId player, string creatureId)
        {
            var creature = _current?.Find(creatureId);
            var flyer = _targets.Of(player);
            if (creature == null || flyer == null || (creature.Holder.HasValue && creature.Holder != player))
            {
                return;
            }
            var definition = creature.Species.Definition.Capture;
            var range = Mathf.Max(definition.Range, definition.HandRange) + _settings.CaptureRangeSlack;
            if (Vector2.Distance(flyer.Position, creature.Position) > range)
            {
                return;
            }
            Remove(creature);
            var specimen = SpecimenOf(creature, isLive: true, StarsFor(creature.Hp / creature.MaxHp));
            EventBus<CreatureCapturedEvent>.Publish(
                new CreatureCapturedEvent(player, creatureId, specimen, creature.Position));
        }

        private CreatureSpace Populate(MapScene scene)
        {
            var space = new CreatureSpace(scene.Id, scene.Geometry, _targets, _attacks, _settings);
            for (var i = 0; i < scene.Creatures.Count; i++)
            {
                _spawner.Spawn(space, scene.Creatures[i], _random);
            }
            if (BossArena.TryRead(scene, out var arena) && !_story.HasFlag(StoryFlags.BossDefeated))
            {
                space.Boss = new BossFight(new BossDef(_content, GameIds.Boss), arena, scene.Id, space.Context,
                    BossHpScale, RefreshActive, () => BossLosses);
            }
            return space;
        }

        private bool TryDamageBoss(string partId, float amount, string toolId)
        {
            var boss = _current.Boss;
            if (boss == null || !boss.TryDamage(partId, amount, toolId, out var dealt, out var part))
            {
                return false;
            }
            EventBus<CreatureHitEvent>.Publish(new CreatureHitEvent(partId, dealt, part.Position));
            if (boss.IsDefeated)
            {
                EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(boss.Id, boss.Position));
            }
            return true;
        }

        // The table has a row per crew size that was tuned; a bigger crew uses the largest one it has.
        private float BossHpScale(int crew)
        {
            for (var size = crew; size > 1; size--)
            {
                if (_content.TryNumber(ScalingTable, $"boss_{size}p", BossHpScaleField, out var scale))
                {
                    return scale;
                }
            }
            return 1f;
        }

        private int StarsFor(float hpShare)
        {
            if (hpShare >= _settings.ThreeStarHpShare - StepTimer.Tolerance)
            {
                return 3;
            }
            return hpShare >= _settings.TwoStarHpShare - StepTimer.Tolerance ? 2 : 1;
        }

        private Specimen SpecimenOf(Creature creature, bool isLive, int stars)
        {
            return new Specimen
            {
                // Creature ids repeat on the next trip, specimens stay in storage.
                Id = $"{_trip.TripIndex}/{creature.Id}",
                SpeciesId = creature.SpeciesId,
                WeightGrams = creature.WeightGrams,
                IsLive = isLive,
                Stars = stars
            };
        }

        private void Remove(Creature creature)
        {
            _current.Remove(creature);
            RefreshActive();
        }

        private void RefreshActive()
        {
            _active = new List<ICreature>();
            if (_current == null)
            {
                return;
            }
            _active.AddRange(_current.Creatures);
            _current.Boss?.CollectTargets(_active);
        }
    }
}
