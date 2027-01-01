using UnityEngine;
using System.IO;
using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Expedition
{
    /// <summary>
    /// The life of a trip: departure, moving between spaces, and the three ways it ends. It knows the
    /// modules that take part only as ITripParticipant.
    /// </summary>
    public sealed class ExpeditionService : IExpedition, ITripMirror, ISyncedStationOxygen, ISimulationSystem, IDisposable, ITripSynced
    {
        private readonly IRequestChannel _requests;
        private readonly IDayCycleAuthority _day;
        private readonly IStory _story;
        private readonly IStationAccess _access;
        private readonly IEquipmentAuthority _equipment;
        private readonly TripLoot _loot;
        private readonly WaysHome _waysHome;
        private readonly TripCrew _crew;
        private readonly uint _firstTripSeed;
        private readonly IStation _station;
        private readonly StationOxygen _oxygen;
        private INetSession _session;

        private readonly List<ITripParticipant> _participants = new();
        private readonly List<ITripSynced> _synced = new();
        private readonly HashSet<PlayerId> _outOfOxygen = new();
        private readonly HashSet<PlayerId> _readyToDepart = new();
        private int _tripIndex;
        // Who flew home; the trip goes on until nobody is still out.
        private readonly Dictionary<PlayerId, float> _returned = new();

        // What each player last had, so that dropping out and back in does not refill the tank.
        private readonly Dictionary<PlayerId, float> _lastOxygen = new();
        private readonly HashSet<PlayerId> _lost = new();
        private bool _hasHostCrew;
        private bool _isRecalled;
        private bool _hasRescued;

        public ExpeditionService(
            IContentDatabase content,
            IRequestChannel requests,
            IDayCycleAuthority day,
            IStory story,
            IStationAccess access,
            IEquipmentAuthority equipment,
            TripLoot loot,
            WaysHome waysHome,
            TripCrew crew,
            IStation station)
        {
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _day = day ?? throw new ArgumentNullException(nameof(day));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _loot = loot ?? throw new ArgumentNullException(nameof(loot));
            _waysHome = waysHome ?? throw new ArgumentNullException(nameof(waysHome));
            _crew = crew ?? throw new ArgumentNullException(nameof(crew));
            _firstTripSeed = FirstTripSeed(content);
            var pumpSeconds = content.Number("StationOxygen", "KH02", "PumpFullSeconds");
            if (!(pumpSeconds > 0f) || float.IsInfinity(pumpSeconds))
            {
                throw new InvalidOperationException("StationOxygen.KH02.PumpFullSeconds must be finite and positive.");
            }
            _oxygen = new StationOxygen(_crew, pumpSeconds, Capacity);
            FollowSession();

            _requests.Register<PumpOxygenRequest>(HandlePump);
            EventBus<EquipmentChangedEvent>.Subscribe(HandleEquipmentChanged);

            _requests.Register<StartTripRequest>(HandleStart);
            _requests.Register<EndTripRequest>(HandleEnd);
            _requests.Register<KeepItemRequest>(HandleKeep);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleSceneChanged);
            EventBus<OxygenDepletedEvent>.Subscribe(HandleOxygenDepleted);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
            EventBus<PodDeliveredEvent>.Subscribe(HandlePodDelivered);
        }

        public TripContext Current { get; private set; }

        public float Elapsed { get; private set; }

        public TripResult LastResult { get; private set; }

        public int Order => SimulationOrder.Expedition;

        public bool IsRunning
        {
            get
            {
                FollowSession();
                // A guest steps a running trip too, for its own way home.
                return Current != null || (_crew.IsHost && _oxygen.HasPumps);
            }
        }

        private float Capacity => _equipment.StatsOf(PlayerId.Local).MaxOxygen;

        public float PumpFullSeconds => _oxygen.PumpFullSeconds;

        public StationOxygenState OxygenOf(PlayerId player) => _oxygen.Of(player);

        public void ApplySnapshot(IReadOnlyList<StationOxygenState> snapshot) => _oxygen.ApplySnapshot(snapshot);

        public Verdict CheckPump(bool departWhenFull) => departWhenFull ? CheckDepart() : _access.CheckInside();

        public Verdict CheckDepart()
        {
            var access = _access.CheckInside();
            if (!access.IsOk)
            {
                return access;
            }
            if (_day.Phase == DayPhase.Sleep)
            {
                return Verdict.No("daycycle.time-to-sleep");
            }
            // The night is out of bounds until the first order is delivered and the workshop runs (T40).
            return _day.Phase == DayPhase.Evening
                && !(_story.HasReached(GameIds.MilestoneFirstOrder) && _station.IsWorking(GameIds.RoomWorkshop))
                ? Verdict.No("expedition.night-locked")
                : Verdict.Ok;
        }

        public void AddParticipant(ITripParticipant participant)
        {
            if (participant == null)
            {
                throw new ArgumentNullException(nameof(participant));
            }
            var index = _participants.Count;
            while (index > 0 && _participants[index - 1].Order > participant.Order)
            {
                index--;
            }
            _participants.Insert(index, participant);
        }

        public void RemoveParticipant(ITripParticipant participant)
        {
            _participants.Remove(participant);
        }

        public bool IsHome(PlayerId player) => _returned.ContainsKey(player);

        /// <summary>
        /// Trips end here, after every other system of the step: ending one inside the player's or the
        /// interaction's step would pull the map away from systems still using it. Getting home beats
        /// running out of Oxy in the same step.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (Current == null)
            {
                StepPumps(deltaTime);
                return;
            }
            // A guest only watches for its own way home: the round door and leaving the corridor once.
            if (_crew.TryGetLocalPosition(out var position))
            {
                _waysHome.Track(position, deltaTime);
            }
            if (!_crew.IsHost)
            {
                return;
            }
            Elapsed += deltaTime;
            TrackCrewOxygen();
            if ((_returned.Count > 0 || _outOfOxygen.Count > 0) && IsNobodyStillOut())
            {
                End(_returned.Count > 0 ? TripOutcome.Returned : TripOutcome.OutOfOxygen);
            }
        }

        public ExpeditionSaveData Capture()
        {
            return new ExpeditionSaveData
            {
                Oxygen = _oxygen.Capture(),
                FlyingProfiles = Current == null ? null : CaptureFlyingProfiles(),
                TripIndex = _tripIndex,
                IsTripRunning = Current != null,
                LastResult = LastResult ?? new TripResult()
            };
        }

        /// <param name="data">Null for a new world: no trip yet.</param>
        public void Restore(ExpeditionSaveData data)
        {
            if (Current != null)
            {
                // Another world was opened over a running trip; it goes away without any outcome.
                Clear();
            }
            _readyToDepart.Clear();
            _oxygen.Restore(data?.Oxygen, Capacity);
            _tripIndex = data?.TripIndex ?? 0;
            LastResult = data?.LastResult is { Outcome: not TripOutcome.None } ? data.LastResult : null;
            if (LastResult != null)
            {
                // JsonUtility writes a missing text as "".
                LastResult.KeptItemId = NullIfEmpty(LastResult.KeptItemId);
                LastResult.KeptSpecimenId = NullIfEmpty(LastResult.KeptSpecimenId);
            }
            if (data is { IsTripRunning: true })
            {
                var abandoned = _oxygen.Capture();
                foreach (var profile in data.FlyingProfiles ?? new List<string> { _crew.ProfileOf(_crew.Session.LocalPlayer) })
                {
                    abandoned.RemoveAll(tank => tank.Profile == profile);
                    abandoned.Add(new SavedOxygen { Profile = profile, HasAmount = true, Amount = 0f });
                }
                _oxygen.Restore(abandoned, Capacity);
                LastResult = new TripResult { Outcome = TripOutcome.Abandoned, TripIndex = _tripIndex };
                _day.CompletePhase();
                EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(
                    new TextRef("expedition.abandoned", new TextRef("daycycle.phase." + _day.Phase)), NoticeKind.Warning));
            }
        }

        public void Dispose()
        {
            _session.PlayerLeft -= HandlePlayerLeft;
            EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipmentChanged);
            _requests.Unregister<PumpOxygenRequest>(HandlePump);
            _requests.Unregister<StartTripRequest>(HandleStart);
            _requests.Unregister<EndTripRequest>(HandleEnd);
            _requests.Unregister<KeepItemRequest>(HandleKeep);
            EventBus<TripSceneChangedEvent>.Unsubscribe(HandleSceneChanged);
            EventBus<OxygenDepletedEvent>.Unsubscribe(HandleOxygenDepleted);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
            EventBus<PodDeliveredEvent>.Unsubscribe(HandlePodDelivered);
        }

        private static string NullIfEmpty(string text)
        {
            return string.IsNullOrEmpty(text) ? null : text;
        }

        private static uint FirstTripSeed(IContentDatabase content)
        {
            foreach (var row in content.Rows("GameRule"))
            {
                if (row.Id == "FirstTripSeed")
                {
                    return (uint)row.Int("Value");
                }
            }
            throw new KeyNotFoundException("GameRule.csv has no FirstTripSeed.");
        }

        public TripContext NextTrip => Trip(_tripIndex + 1);

        private TripContext Trip(int index) => new(index,
            TripSeed.For(_crew.WorldSeed, _day.Day, _station.IsWorking(GameIds.RoomMooring), _firstTripSeed),
            _day.Phase, _crew.Players.Count);

        private void FollowSession()
        {
            var current = _crew.Session;
            if (ReferenceEquals(_session, current))
            {
                return;
            }
            if (_session != null)
            {
                _session.PlayerLeft -= HandlePlayerLeft;
                _oxygen.StopAll();
                _readyToDepart.Clear();
                // A followed trip ends with the session that told it.
                if (Current != null)
                {
                    Clear();
                }
            }
            _session = current;
            _session.PlayerLeft += HandlePlayerLeft;
        }

        private void HandlePlayerLeft(PlayerId player)
        {
            _readyToDepart.Remove(player);
            if (!_crew.IsHost)
            {
                return;
            }
            if (Current != null)
            {
                // Even if no step sees them gone, the tank they come back with is not believed.
                if (_lastOxygen.ContainsKey(player))
                {
                    _lost.Add(player);
                }

                _outOfOxygen.Remove(player);
                _oxygen.RecordTripEnd(player, 0f);
                SaveOxygen();
            }
            else if (_oxygen.Stop(player))
            {
                SaveOxygen();
            }
        }

        private void HandleEquipmentChanged(EquipmentChangedEvent e)
        {
            if (_crew.IsHost)
            {
                _oxygen.SetCapacity(Capacity);
            }
        }

        private List<string> CaptureFlyingProfiles()
        {
            var profiles = new List<string>();
            foreach (var player in _crew.Players)
            {
                profiles.Add(_crew.ProfileOf(player));
            }
            return profiles;
        }

        private void HandlePump(PlayerId sender, PumpOxygenRequest request)
        {
            FollowSession();
            if (!_crew.IsHost || !IsCrewMember(sender))
            {
                return;
            }
            if (request.IsPumping)
            {
                if (Current == null && CheckPump(request.DepartWhenFull).IsOk)
                {
                    _oxygen.Start(sender, request.DepartWhenFull);
                }
            }
            else
            {
                if (request.DepartWhenFull)
                {
                    _readyToDepart.Remove(sender);
                }
                if (_oxygen.Stop(sender))
                {
                    SaveOxygen();
                }
            }
        }

        private void StepPumps(float seconds)
        {
            if (!CheckPump(false).IsOk)
            {
                _oxygen.StopAll();
                _readyToDepart.Clear();
                SaveOxygen();
                return;
            }
            var completed = false;
            foreach (var player in _crew.Players)
            {
                if (_oxygen.Advance(player, seconds, out var departWhenFull))
                {
                    completed = true;
                    if (departWhenFull && CheckDepart().IsOk)
                    {
                        _readyToDepart.Add(player);
                    }
                }
            }
            if (completed)
            {
                SaveOxygen();
                if (_readyToDepart.Count > 0)
                {
                    TryStart();
                }
            }
        }

        private static void SaveOxygen()
        {
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private bool IsCrewMember(PlayerId sender)
        {
            foreach (var player in _crew.Players)
            {
                if (player == sender)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleStart(PlayerId sender, StartTripRequest request)
        {
            // A session that began this very frame must not take the new trip for a leftover of the last one.
            FollowSession();
            if (_crew.IsHost && IsCrewMember(sender) && CheckDepart().IsOk && _oxygen.Of(sender).IsFull)
            {
                _readyToDepart.Add(sender);
                TryStart();
            }
        }

        private void TryStart()
        {
            if (Current != null || !CheckDepart().IsOk)
            {
                return;
            }
            foreach (var player in _crew.Players)
            {
                if (!_oxygen.Of(player).IsFull)
                {
                    return;
                }
            }
            _readyToDepart.Clear();
            _tripIndex++;
            LastResult = null;
            Elapsed = 0f;
            _returned.Clear();
            _lastOxygen.Clear();
            _lost.Clear();
            _outOfOxygen.Clear();
            foreach (var player in _crew.Players)
            {
                _equipment.PackBottles(player);
            }
            Current = Trip(_tripIndex);
            _waysHome.BeginTrip();
            for (var i = 0; i < _participants.Count; i++)
            {
                _participants[i].BeginTrip(Current);
            }
            EnterScene();
            EventBus<TripStartedEvent>.Publish(new TripStartedEvent(Current));
            // Later moves are published by the map; the arrival itself only ends here.
            EventBus<TripSceneChangedEvent>.Publish(new TripSceneChangedEvent(null, _crew.Scene.Id));
            // Saved while out: quitting from here on costs the trip.
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private void HandleEnd(PlayerId sender, EndTripRequest request)
        {
            if (Current == null)
            {
                return;
            }
            switch (request.Outcome)
            {
                case TripOutcome.Returned:
                    if (!_returned.ContainsKey(sender)
                        && _crew.TryGetPosition(sender, out var position) && _waysHome.IsAtExit(position))
                    {
                        // Getting home beats running out in the same step.
                        _outOfOxygen.Remove(sender);
                        _returned[sender] = _crew.OxygenOf(sender) ?? 0f;
                        _isRecalled |= request.ByBeacon;
                        if (request.ByBeacon)
                        {
                            EventBus<RecallCompletedEvent>.Publish(new RecallCompletedEvent(position));
                        }
                        if (_crew.IsLocal(sender) && !IsNobodyStillOut())
                        {
                            _waysHome.Close();
                            _crew.BoardLocal();
                        }
                    }
                    break;
                case TripOutcome.OutOfOxygen:
                    if (!_returned.ContainsKey(sender))
                    {
                        _outOfOxygen.Add(sender);
                    }
                    break;
                case TripOutcome.Abandoned:
                    // Comes from the pause menu, where no step runs. A guest who quits leaves the trip to the others.
                    if (_crew.IsLocal(sender))
                    {
                        End(TripOutcome.Abandoned);
                    }
                    break;
            }
        }

        private void HandleKeep(PlayerId sender, KeepItemRequest request)
        {
            if (LastResult != null && _loot.TryKeep(LastResult, request))
            {
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }

        // The start of a trip is reported too, but there the participants already entered.
        private void HandleSceneChanged(TripSceneChangedEvent e)
        {
            if (Current != null && e.FromSceneId != null)
            {
                EnterScene();
            }
        }

        private void HandleOxygenDepleted(OxygenDepletedEvent e)
        {
            if (Current != null && _crew.IsLocal(e.Player))
            {
                _requests.Send(new EndTripRequest { Outcome = TripOutcome.OutOfOxygen });
            }
        }

        private void HandlePhaseChanged(DayPhaseChangedEvent e)
        {
            _readyToDepart.Clear();
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            _readyToDepart.Clear();
            LastResult = null;
        }

        private void HandlePodDelivered(PodDeliveredEvent e)
        {
            _hasRescued = Current != null;
        }

        private void EnterScene()
        {
            var scene = _crew.Scene;
            for (var i = 0; i < _participants.Count; i++)
            {
                _participants[i].EnterScene(scene);
            }
        }

        private bool IsNobodyStillOut()
        {
            var players = _crew.Players;
            for (var i = 0; i < players.Count; i++)
            {
                if (!_outOfOxygen.Contains(players[i]) && !_returned.ContainsKey(players[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private void End(TripOutcome outcome)
        {
            var result = new TripResult { Outcome = outcome, TripIndex = _tripIndex, Seconds = Elapsed, HasRescued = _hasRescued };
            result.ByBeacon = outcome == TripOutcome.Returned && _isRecalled;
            var players = _crew.Players;
            var bottlesLeft = new int[players.Count];
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                var isHome = _returned.TryGetValue(player, out var oxygenHome);
                _oxygen.RecordTripEnd(player, outcome == TripOutcome.Returned && isHome ? oxygenHome : 0f);
                var cargo = _crew.CargoOf(player);
                // With nobody home the crew picks one thing from what everyone carried; otherwise
                // only what was flown home counts.
                if (cargo != null && (isHome || outcome != TripOutcome.Returned))
                {
                    TripLoot.Record(result, cargo);
                    bottlesLeft[i] = isHome && outcome == TripOutcome.Returned ? cargo.Bottles : 0;
                }
            }

            Clear();
            LastResult = result;
            for (var i = 0; i < players.Count; i++)
            {
                _equipment.UnpackBottles(players[i], bottlesLeft[i]);
            }
            if (outcome == TripOutcome.Returned)
            {
                _loot.StoreAll(result);
            }
            else if (outcome == TripOutcome.OutOfOxygen)
            {
                _loot.OfferChoice(result);
            }
            _day.CompletePhase();
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(result));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        public TripHeader ReadHeader()
        {
            var trip = Current;
            return trip == null
                ? new TripHeader
                {
                    SceneId = "",
                    EndedTripIndex = LastResult?.TripIndex ?? 0,
                    Outcome = (int)(LastResult?.Outcome ?? default)
                }
                : new TripHeader
                {
                    IsRunning = true,
                    TripIndex = trip.TripIndex,
                    Seed = trip.Seed,
                    Phase = (int)trip.Phase,
                    DepartureCrewCount = trip.DepartureCrewCount,
                    SceneId = _crew.Scene?.Id ?? "",
                    Elapsed = Elapsed,
                    IsFirstMap = !_station.IsWorking(GameIds.RoomMooring)
                };
        }

        public IReadOnlyList<ITripSynced> Synced
        {
            get
            {
                _synced.Clear();
                if (Current != null)
                {
                    _synced.Add(this);
                }

                for (var i = 0; Current != null && i < _participants.Count; i++)
                {
                    if (_participants[i] is ITripSynced synced)
                    {
                        _synced.Add(synced);
                    }
                }
                return _synced;
            }
        }

        public string SyncKey => "crew";

        public void WriteSync(BinaryWriter writer)
        {
            writer.Write(_returned.Count);
            foreach (var player in _returned.Keys)
            {
                writer.Write(player.Value);
            }

            writer.Write(_lastOxygen.Count);
            foreach (var (player, oxygen) in _lastOxygen)
            {
                writer.Write(player.Value);
                // Whole units: the tank drains every step and this must not resend every time.
                writer.Write(Mathf.Ceil(oxygen));
            }
        }

        public void ReadSync(BinaryReader reader)
        {
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var home = new PlayerId(reader.ReadUInt64());
                _returned[home] = 0f;
                if (_crew.IsLocal(home))
                {
                    _waysHome.Close();
                    _crew.BoardLocal();
                }
            }

            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var player = new PlayerId(reader.ReadUInt64());
                var oxygen = reader.ReadSingle();
                // Only the first word of a trip: later ones are this machine's own tank, echoed late.
                if (!_hasHostCrew && _crew.IsLocal(player))
                {
                    _crew.ResumeLocalOxygen(oxygen);
                }
            }

            _hasHostCrew = true;
        }

        private void TrackCrewOxygen()
        {
            var players = _crew.Players;
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (_crew.IsLocal(player))
                {
                    continue;
                }

                if (_crew.OxygenOf(player) is not { } oxygen)
                {
                    if (_lastOxygen.ContainsKey(player))
                    {
                        _lost.Add(player);
                    }
                }
                // Back with a full tank until its machine hears what it had.
                else if (!_lost.Contains(player) || oxygen <= _lastOxygen[player] + 1f)
                {
                    _lost.Remove(player);
                    _lastOxygen[player] = oxygen;
                }
            }
        }

        // The host settles the trip; a client only needs the report of what came home.
        private void EndFollowed(TripOutcome outcome)
        {
            var result = new TripResult
            {
                Outcome = outcome, TripIndex = Current.TripIndex, Seconds = Elapsed, HasRescued = _hasRescued
            };
            var players = _crew.Players;
            for (var i = 0; i < players.Count; i++)
            {
                if (_crew.CargoOf(players[i]) is { } cargo)
                {
                    TripLoot.Record(result, cargo);
                }
            }

            Clear();
            LastResult = result;
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(result));
        }

        // The client joins the trip to fly and to see it; the host alone steps and settles it.
        public void Follow(in TripHeader header)
        {
            if (_crew.IsHost)
            {
                return;
            }
            FollowSession();
            if (Current != null && !header.IsRunning && header.EndedTripIndex == Current.TripIndex)
            {
                EndFollowed((TripOutcome)header.Outcome);
            }
            else if (Current != null && (!header.IsRunning || Current.TripIndex != header.TripIndex))
            {
                Clear();
            }
            if (!header.IsRunning)
            {
                return;
            }
            _tripIndex = header.TripIndex;
            Elapsed = header.Elapsed;
            if (Current == null)
            {
                _hasHostCrew = false;
                _crew.FollowMap(header.IsFirstMap);
                _waysHome.BeginTrip();
                Current = new TripContext(header.TripIndex, header.Seed, (DayPhase)header.Phase, header.DepartureCrewCount);
                for (var i = 0; i < _participants.Count; i++)
                {
                    _participants[i].BeginTrip(Current);
                }
                EnterScene();
                EventBus<TripStartedEvent>.Publish(new TripStartedEvent(Current));
                EventBus<TripSceneChangedEvent>.Publish(new TripSceneChangedEvent(null, _crew.Scene.Id));
            }
            _crew.MoveTo(header.SceneId);
        }

        private void Clear()
        {
            Current = null;
            _hasRescued = false;
            _returned.Clear();
            _outOfOxygen.Clear();
            for (var i = 0; i < _participants.Count; i++)
            {
                _participants[i].EndTrip();
            }
        }
    }
}
