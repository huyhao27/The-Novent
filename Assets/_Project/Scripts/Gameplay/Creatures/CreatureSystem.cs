using System;
using System.Collections.Generic;
using System.IO;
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
    public sealed class CreatureSystem : ICreatures, ISimulationSystem, ITripParticipant, ITripSynced
    {
        private const string RandomStream = "creatures";
        private const string ScalingTable = "CombatScalingProfile";
        private const string BossHpScaleField = "BossHPScale";
        // Web 164, creature/index.mjs: DAY_BAT.
        private const string CaptureLessonSpecies = "DL-G01";
        private const float CaptureLessonRange = 7f;
        private const float CaptureLessonSeconds = 20f;

        private readonly IContentDatabase _content;
        private readonly IStoryAuthority _story;
        private readonly IStorage _storage;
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
        private float _stepSeconds;
        private Creature _captureLesson;
        private double _captureLessonTimeLeft;

        // Client side: what the host last said is alive here.
        private readonly Dictionary<string, CreatureMirror> _mirrors = new();
        private BossMirror _bossMirror;
        private bool _hasHostState;

        // Blows on other players' flyers, which only their own machines can take. The last few are
        // resent with every state; the sequence number keeps each from landing twice.
        private const int HitsKept = 16;
        // More than twice the widest half view (6.5 u tall at 21:9 is 15.6 u wide).
        private const float SyncRange = 40f;
        private readonly List<(int Sequence, PlayerId Player, FlyerHit Hit)> _remoteHits = new(HitsKept);
        private readonly IFlyers _flyers;
        private int _hitSequence;
        private int _lastHitTaken;

        internal int BossLosses { get; private set; }

        // Replaced instead of edited: a tool may be reading the list when its own shot removes a creature.
        private List<ICreature> _active = new();
        private readonly List<ICreature> _near = new();

        /// <param name="session">Read on every use: hosting and joining replace the session.</param>
        public CreatureSystem(IContentDatabase content, IFlyers flyers, IStoryAuthority story, Func<INetSession> session,
            CreaturesSettings settings, BehaviorRegistry behaviors, Predicate<PlayerId> isHome = null, IStorage storage = null)
        {
            _content = content;
            _story = story;
            _storage = storage;
            _session = session;
            _settings = settings;
            _flyers = flyers;
            _targets = new FlyerTargets(flyers, isHome);
            _attacks = new AttackRunner(new FlyerStriker(flyers, RememberHit));
            _spawner = new CreatureSpawner(new SpeciesCatalog(content, behaviors), settings);
        }

        public IReadOnlyList<ICreature> Active => _active;

        public IBoss Boss => _bossMirror != null
            ? _bossMirror
            : _current?.Boss == null || _current.Boss.IsDefeated ? null : _current.Boss;

        private Vector2? _bossFall;
        private Vector2? _mirroredBossDeath;
        private bool _canShowMirroredFall;

        public Vector2? BossFall => _session().IsHost ? _bossFall : _canShowMirroredFall ? _mirroredBossDeath : null;

        public Vector2? BossDeathPosition => _session().IsHost ? _bossFall : _mirroredBossDeath;

        public int Order => SimulationOrder.Creatures;

        public bool IsRunning => _session().IsHost ? _current != null : _mirrors.Count > 0;

        public PlayerId LocalPlayer => _session().LocalPlayer;

        internal bool CanUseTools(PlayerId player)
        {
            var flyer = _targets.Of(player);
            if (_flyers.Local?.UsesHostOxygen != true)
            {
                return true;
            }
            return flyer != null && flyer.IsOutside && !flyer.IsSuffocating && flyer.Oxygen > 0f;
        }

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
            ClearMirrors();
            _remoteHits.Clear();
            _hitSequence = 0;
            _lastHitTaken = 0;
            _bossFall = _mirroredBossDeath = null;
            _canShowMirroredFall = false;
            _hasHostState = false;
            RefreshActive();
        }

        public void EnterScene(MapScene scene)
        {
            // A client only shows what the host tells it.
            if (!_session().IsHost)
            {
                ClearMirrors();
                RefreshActive();
                return;
            }

            if (_captureLesson != null)
            {
                _captureLesson.IsCaptureLessonTarget = false;
            }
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
            _captureLesson = null;
            _trip = null;
            _spaces.Clear();
            _current = null;
            ClearMirrors();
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

        public BossRetrySaveData CaptureBossRetries() => new() { Losses = BossLosses };

        public void RestoreBossRetries(BossRetrySaveData data)
        {
            BossLosses = data?.Losses ?? 0;
            _wasFightingAtTripEnd = false;
        }

        public void Step(float deltaTime)
        {
            if (!_session().IsHost)
            {
                foreach (var mirror in _mirrors.Values)
                {
                    mirror.Step(deltaTime);
                }

                return;
            }

            _stepSeconds = deltaTime;
            UpdateCaptureLesson();
            _current.Step(deltaTime);
            // It waits for a player who flew off: only time spent beside it counts.
            if (_captureLesson is { IsCaptureLessonTarget: true } && IsNearCaptureLesson())
            {
                _captureLessonTimeLeft -= deltaTime;
                if (_captureLessonTimeLeft <= StepTimer.Tolerance)
                {
                    FinishCaptureLesson();
                }
            }
            foreach (var space in _spaces.Values)
            {
                space.Boss?.Step(deltaTime, space == _current);
            }
            _current.KeepGroupsApart();
        }

        private void UpdateCaptureLesson()
        {
            if (!_story.HasReached(GameIds.MilestoneMoored) || _story.HasFlag(StoryFlags.CaptureLessonDone))
            {
                if (_captureLesson != null)
                {
                    _captureLesson.IsCaptureLessonTarget = false;
                    _captureLesson = null;
                }
                return;
            }
            if (_captureLesson != null)
            {
                _captureLesson.IsCaptureLessonTarget = _current.Find(_captureLesson.Id) == _captureLesson;
                return;
            }

            // Older worlds have no capture flag, but may already have brought a specimen home.
            if (_story.HasFlag(StoryFlags.FirstPerfectCatch) || _storage?.Specimens.Count > 0)
            {
                _story.SetFlag(StoryFlags.CaptureLessonDone);
                return;
            }
            var best = CaptureLessonRange * CaptureLessonRange;
            foreach (var creature in _current.Creatures)
            {
                if (creature.SpeciesId != CaptureLessonSpecies || !creature.IsFree)
                {
                    continue;
                }
                var flyer = _targets.Nearest(creature.Position);
                if (flyer == null)
                {
                    continue;
                }
                var distance = (flyer.Position - creature.Position).sqrMagnitude;
                if (distance <= best && (_captureLesson == null || distance < best))
                {
                    _captureLesson = creature;
                    best = distance;
                }
            }
            if (_captureLesson != null)
            {
                _captureLesson.SetMode(CreatureMode.Calm);
                _captureLesson.IsCaptureLessonTarget = true;
                _captureLessonTimeLeft = CaptureLessonSeconds;
            }
        }

        private bool IsNearCaptureLesson()
        {
            var flyer = _targets.Nearest(_captureLesson.Position);
            return flyer != null
                && (flyer.Position - _captureLesson.Position).sqrMagnitude <= CaptureLessonRange * CaptureLessonRange;
        }

        private void FinishCaptureLesson()
        {
            _captureLesson.IsCaptureLessonTarget = false;
            _captureLesson = null;
            _story.SetFlag(StoryFlags.CaptureLessonDone);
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
        // A client's shot says which creature and which tool; the host decides reach and strength.
        private const float ShotLeeway = 3f;

        public void CrewDamage(PlayerId player, string creatureId, string toolId, int toolLevel)
        {
            var weapon = _content.Weapon(toolId, toolLevel);
            if (weapon != null && IsInReach(player, creatureId, weapon.Range))
            {
                Damage(player, creatureId, weapon.Damage, toolId);
            }
        }

        public void CrewStun(PlayerId player, string creatureId, int toolLevel)
        {
            var weapon = _content.Weapon(GameIds.StasisGun, toolLevel);
            if (weapon != null && IsInReach(player, creatureId, weapon.Range))
            {
                Stun(creatureId, weapon.StasisSeconds);
            }
        }

        public void CrewHold(PlayerId player, string creatureId)
        {
            var creature = _current?.Find(creatureId);
            if (creature != null
                && IsInReach(player, creatureId, creature.Species.Definition.Capture.Range))
            {
                Hold(player, creatureId);
            }
        }

        private bool IsInReach(PlayerId player, string creatureId, float range)
        {
            var flyer = _targets.Of(player);
            if (flyer == null || !TryGet(creatureId, out var creature))
            {
                return false;
            }

            var nearest = creature.Position;
            if (creature.HitSegmentEnd is { } end)
            {
                var span = end - nearest;
                var along = span.sqrMagnitude > 0f
                    ? Mathf.Clamp01(Vector2.Dot(flyer.Position - nearest, span) / span.sqrMagnitude)
                    : 0f;
                nearest += span * along;
            }

            return Vector2.Distance(flyer.Position, nearest) <= range + creature.HitRadius + ShotLeeway;
        }

        public string SyncKey => "creatures";

        public void WriteSync(BinaryWriter writer)
        {
            // Only what someone could see: the whole belt every few ticks overflowed a guest's receive queue.
            _near.Clear();
            foreach (var creature in _active)
            {
                if (IsNearCrew(creature))
                {
                    _near.Add(creature);
                }
            }

            writer.Write(_near.Count);
            foreach (var creature in _near)
            {
                CreatureMirror.Write(writer, creature, _stepSeconds);
            }

            var boss = Boss;
            writer.Write(boss != null);
            if (boss != null)
            {
                BossMirror.Write(writer, boss);
            }

            writer.Write(_bossFall.HasValue);
            if (_bossFall is Vector2 fall)
            {
                writer.Write(fall);
            }

            writer.Write(_remoteHits.Count);
            foreach (var (sequence, player, hit) in _remoteHits)
            {
                writer.Write(sequence);
                writer.Write(player.Value);
                writer.Write(hit.SourceId ?? string.Empty);
                writer.Write(hit.OxygenDamage);
                writer.Write(hit.PushVelocity);
                writer.Write(hit.PushSeconds);
                writer.Write(hit.StunSeconds);
                writer.Write(hit.InvulnerableSeconds);
                writer.Write(hit.InterruptsInteraction);
                writer.Write(hit.InterruptsMining);
                writer.Write(hit.InterruptsCapture);
            }
        }

        private bool IsNearCrew(ICreature creature)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                if ((all[i].Position - creature.Position).sqrMagnitude <= SyncRange * SyncRange)
                {
                    return true;
                }
            }

            return false;
        }

        public void ReadSync(BinaryReader reader)
        {
            var seen = new List<CreatureMirror>();
            var hurt = new List<CreatureHitEvent>();
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var id = reader.ReadString();
                var isNew = !_mirrors.TryGetValue(id, out var mirror);
                mirror ??= new CreatureMirror(id);
                var before = mirror.Hp;
                mirror.Read(reader);
                seen.Add(mirror);
                if (!isNew && mirror.Hp < before)
                {
                    hurt.Add(new CreatureHitEvent(id, before - mirror.Hp, mirror.Position));
                }
            }

            _mirrors.Clear();
            foreach (var mirror in seen)
            {
                _mirrors.Add(mirror.Id, mirror);
            }

            if (reader.ReadBoolean())
            {
                _bossMirror ??= new BossMirror();
                _bossMirror.Read(reader);
            }
            else
            {
                _bossMirror = null;
            }

            if (reader.ReadBoolean())
            {
                if (!_mirroredBossDeath.HasValue)
                {
                    // A first snapshot can describe a defeat that happened before the client joined.
                    _canShowMirroredFall = _hasHostState;
                }
                _mirroredBossDeath = reader.ReadVector2();
            }

            TakeHits(reader);
            _hasHostState = true;
            _active = new List<ICreature>(seen);
            foreach (var hit in hurt)
            {
                EventBus<CreatureHitEvent>.Publish(hit);
            }
        }

        private void TakeHits(BinaryReader reader)
        {
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var sequence = reader.ReadInt32();
                var player = new PlayerId(reader.ReadUInt64());
                var hit = new FlyerHit
                {
                    SourceId = reader.ReadString(),
                    OxygenDamage = reader.ReadSingle(),
                    PushVelocity = reader.ReadVector2(),
                    PushSeconds = reader.ReadSingle(),
                    StunSeconds = reader.ReadSingle(),
                    InvulnerableSeconds = reader.ReadSingle(),
                    InterruptsInteraction = reader.ReadBoolean(),
                    InterruptsMining = reader.ReadBoolean(),
                    InterruptsCapture = reader.ReadBoolean()
                };
                if (sequence <= _lastHitTaken)
                {
                    continue;
                }

                _lastHitTaken = sequence;
                // The first state of a late joiner carries blows from before it arrived.
                if (_hasHostState && player == LocalPlayer)
                {
                    _flyers.Local?.TakeHit(hit);
                }
            }
        }

        private void RememberHit(PlayerId player, FlyerHit hit)
        {
            if (_remoteHits.Count == HitsKept)
            {
                _remoteHits.RemoveAt(0);
            }

            _remoteHits.Add((++_hitSequence, player, hit));
        }

        private void ClearMirrors()
        {
            _mirrors.Clear();
            _bossMirror = null;
        }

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
                if (creature.Species.Definition.Population.IsGroupAggro)
                {
                    creature.Species.ReactToHarm(creature, _targets.Of(player), _current.Context);
                }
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
            _story.SetFlag(StoryFlags.CaptureLessonDone);
            Remove(creature);
            var specimen = SpecimenOf(creature, isLive: true, StarsFor(creature.Hp / creature.MaxHp));
            EventBus<CreatureCapturedEvent>.Publish(
                new CreatureCapturedEvent(player, creatureId, specimen, creature.Position));
        }

        private CreatureSpace Populate(MapScene scene)
        {
            var space = new CreatureSpace(scene.Id, scene.Geometry, _targets, _attacks, _settings,
                scene.AirlockPoint, scene.CreatureEmberRadius);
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
                _bossFall = boss.Position;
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
            if (creature == _captureLesson)
            {
                FinishCaptureLesson();
            }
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
