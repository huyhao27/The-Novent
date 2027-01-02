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
        private readonly CrewTripReports _reports;
        private float? _choiceSecondsRemaining;
        private TripResult _lastResult;
        private readonly WaysHome _waysHome;
        private readonly TripCrew _crew;
        private readonly uint _firstTripSeed;
        private readonly IStation _station;
        private readonly StationOxygen _oxygen;
        private readonly RescueSettings _rescueSettings;
        private readonly Dictionary<PlayerId, CrewRescue> _rescue = new();
        private readonly HashSet<PlayerId> _suffocated = new();
        private ulong[] _lastSuffocated;
        private PlayerId _soloPilot;
        private bool _crewCheckpointDirty;
        private INetSession _session;

        private readonly List<ITripParticipant> _participants = new();
        private readonly List<ITripSynced> _synced = new();
        private readonly HashSet<PlayerId> _outOfOxygen = new();
        private readonly HashSet<PlayerId> _readyToDepart = new();
        private int _tripIndex;
        // Who flew home; the trip goes on until nobody is still out.
        private readonly Dictionary<PlayerId, float> _returned = new();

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
            IStation station,
            RescueSettings rescueSettings = null)
        {
            _rescueSettings = rescueSettings ?? new RescueSettings();
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _day = day ?? throw new ArgumentNullException(nameof(day));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _loot = loot ?? throw new ArgumentNullException(nameof(loot));
            _waysHome = waysHome ?? throw new ArgumentNullException(nameof(waysHome));
            _crew = crew ?? throw new ArgumentNullException(nameof(crew));
            _reports = new CrewTripReports(_crew, _loot);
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
            _requests.Register<ShareOxygenRequest>(HandleShareOxygen);
            EventBus<PlayerHitEvent>.Subscribe(HandlePlayerHit);
            _requests.Register<KeepItemRequest>(HandleKeep);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleSceneChanged);
            EventBus<OxygenDepletedEvent>.Subscribe(HandleOxygenDepleted);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
            EventBus<PodDeliveredEvent>.Subscribe(HandlePodDelivered);
        }

        public TripContext Current { get; private set; }

        public float Elapsed { get; private set; }

        public TripResult LastResult => Current == null ? _reports.Local ?? _lastResult : _lastResult;

        public bool IsWaitingForCrewReport { get; private set; }

        public bool HasCrewChoiceDeadline => _choiceSecondsRemaining.HasValue;

        public TripResult PendingCrewChoice => Current != null && _reports.Local is { IsAwaitingChoice: true } report
            ? report : null;

        public int Order => SimulationOrder.Expedition;

        public bool IsRunning
        {
            get
            {
                FollowSession();
                // A guest steps a running trip too, for its own way home.
                return Current != null || (_crew.IsHost && (_oxygen.HasPumps || _choiceSecondsRemaining.HasValue));
            }
        }

        private float Capacity => _equipment.StatsOf(PlayerId.Local).MaxOxygen;

        public float PumpFullSeconds => _oxygen.PumpFullSeconds;

        public StationOxygenState OxygenOf(PlayerId player) => _oxygen.Of(player, _readyToDepart.Contains(player));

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

        public bool IsCrewTrip { get; private set; }

        public bool IsFlying(PlayerId player)
        {
            if (!IsCrewTrip)
            {
                return Current == null || player == _soloPilot;
            }
            return _rescue.TryGetValue(player, out var rescue) && !rescue.ReconnectBy.HasValue
                && !_returned.ContainsKey(player) && !_outOfOxygen.Contains(player);
        }

        public bool TryReadCrewOxygen(PlayerId player, out CrewOxygen oxygen)
        {
            oxygen = default;
            if (_rescue.TryGetValue(player, out var rescue))
            {
                oxygen = rescue.Snapshot;
                return true;
            }
            return false;
        }

        public PlayerId? ShareTarget(IFlyer donor)
        {
            if (!IsCrewTrip || !IsFlying(donor.Owner))
            {
                return null;
            }

            IFlyer closest = null;
            var distance = float.PositiveInfinity;
            foreach (var flyer in _crew.Flyers)
            {
                if (!IsFlying(flyer.Owner) || !CrewRescue.CanShare(donor, flyer, _rescueSettings))
                {
                    continue;
                }
                var next = (donor.Position - flyer.Position).sqrMagnitude;
                if (closest == null || (flyer.IsSuffocating && !closest.IsSuffocating)
                    || (flyer.IsSuffocating == closest.IsSuffocating && next < distance))
                {
                    closest = flyer;
                    distance = next;
                }
            }
            return closest?.Owner;
        }

        /// <summary>
        /// Trips end here, after every other system of the step: ending one inside the player's or the
        /// interaction's step would pull the map away from systems still using it. Getting home beats
        /// running out of Oxy in the same step.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (Current == null)
            {
                if (_crew.IsHost && _choiceSecondsRemaining.HasValue && StepChoices(deltaTime))
                {
                    _reports.Settle();
                    EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
                }
                StepPumps(deltaTime);
                return;
            }
            // A guest only watches for its own way home: the round door and leaving the corridor once.
            if ((!IsCrewTrip || (_crew.TryGetFlyer(_crew.Session.LocalPlayer, out var local) && !local.IsSuffocating))
                && _crew.TryGetLocalPosition(out var position))
            {
                _waysHome.Track(position, deltaTime);
            }
            if (!_crew.IsHost)
            {
                return;
            }
            Elapsed += deltaTime;
            if (IsCrewTrip)
            {
                StepRescue(deltaTime);
            }
            if (IsCrewTrip && _returned.Count > 0 && IsNobodyStillOut())
            {
                _crew.DeliverDockedPods();
            }
            if ((_returned.Count > 0 || _outOfOxygen.Count > 0) && IsNobodyStillOut()
                && (!IsCrewTrip || StepChoices(deltaTime)))
            {
                End(_returned.Count > 0 ? TripOutcome.Returned : TripOutcome.OutOfOxygen);
            }
            else if (_crewCheckpointDirty)
            {
                _crewCheckpointDirty = false;
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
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
                LastResult = _lastResult ?? new TripResult(),
                Reports = _reports.Capture(),
                HasChoiceDeadline = _choiceSecondsRemaining.HasValue,
                ChoiceSecondsRemaining = _choiceSecondsRemaining ?? 0f,
                Crew = IsCrewTrip ? CaptureRescue() : null,
                SuffocatedPlayers = _lastSuffocated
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
            _lastSuffocated = data?.SuffocatedPlayers;
            _reports.Restore(data?.Reports);
            IsWaitingForCrewReport = false;
            _choiceSecondsRemaining = data?.HasChoiceDeadline == true ? data.ChoiceSecondsRemaining : null;
            _lastResult = data?.LastResult is { Outcome: not TripOutcome.None } ? data.LastResult : null;
            if (_lastResult != null)
            {
                // JsonUtility writes a missing text as "".
                _lastResult.KeptItemId = NullIfEmpty(_lastResult.KeptItemId);
                _lastResult.KeptSpecimenId = NullIfEmpty(_lastResult.KeptSpecimenId);
            }
            if (data is { IsTripRunning: true })
            {
                var abandoned = _oxygen.Capture();
                foreach (var profile in data.FlyingProfiles ?? new List<string> { _crew.ProfileOf(_crew.Session.LocalPlayer) })
                {
                    abandoned.RemoveAll(tank => tank.Profile == profile);
                    abandoned.Add(new SavedOxygen { Profile = profile, HasAmount = true, Amount = 0f });
                }
                if (data.Crew != null)
                {
                    foreach (var member in data.Crew)
                    {
                        if (member.HasReturned)
                        {
                            abandoned.RemoveAll(tank => tank.Profile == member.Profile);
                            abandoned.Add(new SavedOxygen
                            {
                                Profile = member.Profile, HasAmount = true, Amount = member.Oxygen
                            });
                            if (member.Cargo != null && _reports.Of(member.Profile) == null)
                            {
                                _loot.StoreAll(member.Cargo);
                            }
                        }
                    }
                }
                _oxygen.Restore(abandoned, Capacity);
                _lastResult = new TripResult { Outcome = TripOutcome.Abandoned, TripIndex = _tripIndex };
                _reports.Settle();
                if (_reports.HasPending)
                {
                    _choiceSecondsRemaining ??= _rescueSettings.KeepChoiceSeconds;
                }
                _day.CompletePhase();
                EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(
                    new TextRef("expedition.abandoned", new TextRef("daycycle.phase." + _day.Phase)), NoticeKind.Warning));
            }
        }

        public void Dispose()
        {
            _session.PlayerLeft -= HandlePlayerLeft;
            _session.PlayerJoined -= HandlePlayerJoined;
            EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipmentChanged);
            _requests.Unregister<PumpOxygenRequest>(HandlePump);
            _requests.Unregister<StartTripRequest>(HandleStart);
            _requests.Unregister<EndTripRequest>(HandleEnd);
            _requests.Unregister<ShareOxygenRequest>(HandleShareOxygen);
            EventBus<PlayerHitEvent>.Unsubscribe(HandlePlayerHit);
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
                _session.PlayerJoined -= HandlePlayerJoined;
                _oxygen.StopAll();
                _readyToDepart.Clear();
                if (!_session.IsHost)
                {
                    _reports.Clear();
                    _lastResult = null;
                    IsWaitingForCrewReport = false;
                }
                // A followed trip ends with the session that told it.
                if (Current != null)
                {
                    Clear();
                }
            }
            _session = current;
            _session.PlayerLeft += HandlePlayerLeft;
            _session.PlayerJoined += HandlePlayerJoined;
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
                if (IsCrewTrip && _rescue.TryGetValue(player, out var rescue)
                    && (IsFlying(player) || _reports.Of(rescue.Profile)?.Result.IsAwaitingChoice == true))
                {
                    CancelSharing(player);
                    if (rescue.HasLostConnection)
                    {
                        FailPlayer(player, false);
                    }
                    else
                    {
                        rescue.HasLostConnection = true;
                        rescue.ReconnectBy = Time.realtimeSinceStartupAsDouble + SeatBook.HoldSeconds;
                        _crewCheckpointDirty = true;
                    }
                }
            }
            else
            {
                if (_oxygen.Stop(player))
                {
                    SaveOxygen();
                }
                StationOxygen.Announce();
                TryStart();
            }
        }

        private void HandlePlayerJoined(PlayerId player)
        {
            if (Current == null)
            {
                StationOxygen.Announce();
            }
            if (!_crew.IsHost || !_rescue.TryGetValue(player, out var rescue) || !rescue.ReconnectBy.HasValue)
            {
                return;
            }
            if (Time.realtimeSinceStartupAsDouble >= rescue.ReconnectBy.Value)
            {
                FailPlayer(player, false);
            }
            rescue.ReconnectBy = null;
        }

        private void HandleEquipmentChanged(EquipmentChangedEvent e)
        {
            if (_crew.IsHost)
            {
                _oxygen.SetCapacity(Capacity);
            }
        }

        private List<SavedCrewMember> CaptureRescue()
        {
            var saved = new List<SavedCrewMember>(_rescue.Count);
            foreach (var (player, rescue) in _rescue)
            {
                var isHome = _returned.TryGetValue(player, out var oxygen);
                var member = new SavedCrewMember
                {
                    Profile = rescue.Profile,
                    Oxygen = isHome ? oxygen : rescue.Snapshot.Oxygen,
                    SuffocationSeconds = rescue.Snapshot.SuffocationSeconds,
                    ProtectionSeconds = rescue.Snapshot.ProtectionSeconds,
                    HasReturned = isHome,
                    HasSuffocated = _suffocated.Contains(player),
                    HasFailed = _outOfOxygen.Contains(player)
                };
                if (isHome && _reports.Of(rescue.Profile) == null && _crew.CargoOf(player) is { } cargo)
                {
                    member.Cargo = new TripResult { TripIndex = _tripIndex, Outcome = TripOutcome.Returned };
                    TripLoot.Record(member.Cargo, cargo);
                    if (cargo.Bottles > 0)
                    {
                        member.Cargo.Items.Add(new ItemAmount(GameIds.OxygenBottle, cargo.Bottles));
                    }
                }
                saved.Add(member);
            }
            return saved;
        }

        private List<string> CaptureFlyingProfiles()
        {
            if (IsCrewTrip)
            {
                var crewProfiles = new List<string>(_rescue.Count);
                foreach (var rescue in _rescue.Values)
                {
                    crewProfiles.Add(rescue.Profile);
                }
                return crewProfiles;
            }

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
                if (Current == null && CheckPump(request.DepartWhenFull).IsOk
                    && (!request.DepartWhenFull || CanReachAirlock(sender)))
                {
                    _oxygen.Start(sender, request.DepartWhenFull);
                }
            }
            else
            {
                if (request.DepartWhenFull && _readyToDepart.Remove(sender))
                {
                    StationOxygen.Announce();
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
                    if (departWhenFull && CheckDepart().IsOk && CanReachAirlock(player)
                        && _readyToDepart.Add(player))
                    {
                        StationOxygen.Announce();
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
            if (_crew.IsHost && IsCrewMember(sender) && CheckDepart().IsOk
                && CanReachAirlock(sender) && _oxygen.Of(sender).IsFull)
            {
                if (_readyToDepart.Add(sender))
                {
                    StationOxygen.Announce();
                }
                TryStart();
            }
        }

        private bool CanReachAirlock(PlayerId player) => _crew.Players.Count <= 1
            || _access.CheckInside(player, StationRooms.Airlock).IsOk;

        private void TryStart()
        {
            if (_readyToDepart.Count == 0 || Current != null || _reports.HasPending || !CheckDepart().IsOk)
            {
                return;
            }
            foreach (var player in _crew.Players)
            {
                if (!_readyToDepart.Contains(player) || !_oxygen.Of(player).IsFull || !CanReachAirlock(player))
                {
                    return;
                }
            }
            _readyToDepart.Clear();
            _tripIndex++;
            _lastResult = null;
            _reports.Clear();
            _choiceSecondsRemaining = null;
            Elapsed = 0f;
            _returned.Clear();
            _lastSuffocated = null;
            _suffocated.Clear();
            _rescue.Clear();
            IsCrewTrip = _crew.Players.Count >= 2;
            if (IsCrewTrip)
            {
                _isRecalled = false;
            }
            _soloPilot = _crew.Session.LocalPlayer;
            _outOfOxygen.Clear();
            foreach (var player in _crew.Players)
            {
                _equipment.PackBottles(player);
                if (IsCrewTrip)
                {
                    _rescue.Add(player, new CrewRescue { Profile = _crew.ProfileOf(player) });
                }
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
            if (!_crew.IsHost || !IsCrewMember(sender))
            {
                return;
            }
            if (Current == null)
            {
                if (request.Outcome == TripOutcome.Abandoned && !_crew.IsLocal(sender)
                    && _reports.AutoKeep(_crew.ProfileOf(sender)))
                {
                    SettleRestoredReports();
                }
                return;
            }
            switch (request.Outcome)
            {
                case TripOutcome.Returned:
                    if (!_returned.ContainsKey(sender) && IsFlying(sender)
                        && _crew.TryGetFlyer(sender, out var flyer) && !flyer.IsSuffocating
                        && CanReturn(flyer.RequestPosition, request.ByBeacon))
                    {
                        ReturnPlayer(sender, flyer, request.ByBeacon);
                    }
                    break;
                case TripOutcome.OutOfOxygen:
                    if (!IsCrewTrip && _crew.IsLocal(sender) && !_returned.ContainsKey(sender))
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
                    else if (IsCrewTrip && (IsFlying(sender) || _reports.Of(sender)?.Result.IsAwaitingChoice == true))
                    {
                        FailPlayer(sender, false);
                    }
                    break;
            }
        }

        private bool CanReturn(Vector2 position, bool byBeacon)
        {
            if (!IsCrewTrip)
            {
                return _waysHome.IsAtExit(position);
            }
            return byBeacon ? _waysHome.IsAtBeacon(position) : _waysHome.IsAtAirlockForReturn(position);
        }

        private void HandleKeep(PlayerId sender, KeepItemRequest request)
        {
            if (!_crew.IsHost || !IsCrewMember(sender))
            {
                return;
            }

            if (_reports.TryKeep(sender, request))
            {
                if (Current == null)
                {
                    SettleRestoredReports();
                }
                else
                {
                    EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
                }
            }
            else if (_crew.IsLocal(sender) && !IsCrewTrip && _lastResult != null
                && (request.TripIndex == 0 || request.TripIndex == _lastResult.TripIndex)
                && _loot.TryKeep(_lastResult, request))
            {
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }

        private void SettleRestoredReports()
        {
            _reports.Settle();
            if (!_reports.HasPending)
            {
                _choiceSecondsRemaining = null;
            }
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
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
            if (Current != null && !IsCrewTrip && _crew.IsLocal(e.Player))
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
            if (!_reports.HasPending)
            {
                _lastResult = null;
                _reports.Clear();
            }
        }

        private void HandlePodDelivered(PodDeliveredEvent e)
        {
            _hasRescued = Current != null;
            _crewCheckpointDirty |= IsCrewTrip;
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
            if (IsCrewTrip)
            {
                return _returned.Count + _outOfOxygen.Count == _rescue.Count;
            }

            return _outOfOxygen.Contains(_soloPilot) || _returned.ContainsKey(_soloPilot);
        }

        private bool StepChoices(float deltaTime)
        {
            if (!_reports.HasPending)
            {
                _choiceSecondsRemaining = null;
                return true;
            }

            _choiceSecondsRemaining = _choiceSecondsRemaining.HasValue
                ? Mathf.Max(0f, _choiceSecondsRemaining.Value - deltaTime)
                : _rescueSettings.KeepChoiceSeconds;
            if (_choiceSecondsRemaining > 0f)
            {
                return false;
            }

            _reports.AutoKeepAll();
            _choiceSecondsRemaining = null;
            return true;
        }

        private void End(TripOutcome outcome)
        {
            var result = new TripResult { Outcome = outcome, TripIndex = _tripIndex, Seconds = Elapsed, HasRescued = _hasRescued };
            result.ByBeacon = outcome == TripOutcome.Returned && _isRecalled;
            if (IsCrewTrip)
            {
                EndCrew(result);
                return;
            }
            var isHome = _returned.TryGetValue(_soloPilot, out var oxygenHome);
            var hasReturned = isHome && outcome == TripOutcome.Returned;
            _oxygen.RecordTripEnd(_soloPilot, hasReturned ? oxygenHome : 0f);
            var cargo = _crew.CargoOf(_soloPilot);
            if (cargo != null && (isHome || outcome != TripOutcome.Returned))
            {
                TripLoot.Record(result, cargo);
            }
            var bottlesLeft = hasReturned ? cargo?.Bottles ?? 0 : 0;

            Clear();
            _lastResult = result;
            _equipment.UnpackBottles(_soloPilot, bottlesLeft);
            if (outcome == TripOutcome.Returned)
            {
                _loot.StoreAll(result);
            }
            else if (outcome == TripOutcome.OutOfOxygen)
            {
                _loot.OfferChoice(result, requireSelection: true);
            }
            _day.CompletePhase();
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(result));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private void EndCrew(TripResult result)
        {
            if (_reports.HasPending)
            {
                _reports.AutoKeepAll();
            }
            var members = new List<PlayerId>(_rescue.Keys);
            foreach (var player in members)
            {
                var rescue = _rescue[player];
                var isHome = _returned.TryGetValue(player, out var oxygen);
                _oxygen.RecordTripEnd(rescue.Profile, oxygen);
                var report = _reports.Of(rescue.Profile);
                if (report == null)
                {
                    _reports.Record(player, rescue.Profile, NewCrewResult(TripOutcome.Abandoned));
                    continue;
                }
                report.Result.Seconds = Elapsed;
                report.Result.HasRescued = _hasRescued;
                if (isHome)
                {
                    result.Items.AddRange(report.Result.Items);
                    result.Specimens.AddRange(report.Result.Specimens);
                }
            }

            _lastSuffocated = PlayerValues(_suffocated, _suffocated.Count);
            Clear();
            _lastResult = result;
            foreach (var player in members)
            {
                _equipment.UnpackBottles(player, 0);
            }
            _reports.Settle();
            _day.CompletePhase();
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(result));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private static ulong[] PlayerValues(IEnumerable<PlayerId> players, int count)
        {
            var values = new ulong[count];
            var index = 0;
            foreach (var player in players)
            {
                values[index++] = player.Value;
            }
            return values;
        }

        private TripResult NewCrewResult(TripOutcome outcome) => new()
        {
            Outcome = outcome, TripIndex = _tripIndex, Seconds = Elapsed, HasRescued = _hasRescued
        };

        public TripHeader ReadHeader()
        {
            var trip = Current;
            return trip == null
                ? new TripHeader
                {
                    SceneId = "",
                    EndedTripIndex = _lastResult?.TripIndex ?? 0,
                    Outcome = (int)(_lastResult?.Outcome ?? default),
                    SuffocatedPlayers = _lastSuffocated
                }
                : new TripHeader
                {
                    IsRunning = true,
                    IsCrewTrip = IsCrewTrip,
                    SoloPilot = _soloPilot.Value,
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
                _synced.Add(this);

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

            writer.Write(_rescue.Count);
            foreach (var (player, rescue) in _rescue)
            {
                var oxygen = rescue.Snapshot;
                writer.Write(player.Value);
                writer.Write(oxygen.Oxygen);
                writer.Write(oxygen.BottleRestoreLeft);
                writer.Write(oxygen.SuffocationSeconds);
                writer.Write(oxygen.ProtectionSeconds);
                writer.Write(oxygen.SceneId ?? "");
                writer.Write(oxygen.Position.x);
                writer.Write(oxygen.Position.y);
                writer.Write(oxygen.IsSharing);
                writer.Write(rescue.ReconnectBy.HasValue);
                writer.Write(_outOfOxygen.Contains(player));
                writer.Write(_suffocated.Contains(player));
            }
            _reports.Write(writer);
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

            var crewSize = reader.ReadInt32();
            for (var i = 0; i < crewSize; i++)
            {
                var player = new PlayerId(reader.ReadUInt64());
                var oxygen = new CrewOxygen(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(),
                    reader.ReadString(), new Vector2(reader.ReadSingle(), reader.ReadSingle()), reader.ReadBoolean());
                var isDisconnected = reader.ReadBoolean();
                var hasFailed = reader.ReadBoolean();
                var hasSuffocated = reader.ReadBoolean();
                _rescue[player] = new CrewRescue { Snapshot = oxygen, ReconnectBy = isDisconnected ? 0d : null };
                if (hasFailed)
                {
                    _outOfOxygen.Add(player);
                }
                if (hasSuffocated)
                {
                    PublishSuffocated(player);
                }
                if (_crew.IsLocal(player))
                {
                    _crew.ApplyLocalOxygen(oxygen);
                }
            }

            _reports.Read(reader);
            if (Current == null)
            {
                IsWaitingForCrewReport = false;
            }
            if (IsCrewTrip && !IsFlying(_crew.Session.LocalPlayer))
            {
                _waysHome.Close();
                _crew.BoardLocal();
            }
        }

        private void HandleShareOxygen(PlayerId sender, ShareOxygenRequest request)
        {
            if (!_crew.IsHost || Current == null || request.TripIndex != Current.TripIndex
                || !_rescue.TryGetValue(sender, out var rescue) || !IsCrewMember(sender))
            {
                return;
            }

            var recipient = new PlayerId(request.Recipient);
            rescue.Recipient = request.IsHeld && TryShare(sender, recipient, out _, out _) ? recipient : null;
        }

        private bool TryShare(PlayerId sender, PlayerId recipient, out IFlyer donor, out IFlyer receiver)
        {
            donor = receiver = null;
            return IsFlying(sender) && IsFlying(recipient) && IsCrewMember(sender) && IsCrewMember(recipient)
                && _crew.TryGetFlyer(sender, out donor) && _crew.TryGetFlyer(recipient, out receiver)
                && donor is IRescueFlyer && receiver is IRescueFlyer
                && CrewRescue.CanShare(donor, receiver, _rescueSettings);
        }

        private void HandlePlayerHit(PlayerHitEvent e) => CancelSharing(e.Player);

        private void CancelSharing(PlayerId player)
        {
            foreach (var (sender, rescue) in _rescue)
            {
                if (sender == player || rescue.Recipient == player)
                {
                    rescue.Recipient = null;
                }
            }
        }

        private void StepRescue(float deltaTime)
        {
            // Preserve exact step boundaries when a decimal simulation interval was supplied as a float.
            var seconds = (double)(decimal)deltaTime;
            foreach (var (player, rescue) in _rescue)
            {
                rescue.HasReceivedOxygen = false;
                rescue.HasGivenOxygen = false;
                rescue.StartedThisStep = false;
                if (rescue.ReconnectBy is { } deadline)
                {
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                    {
                        FailPlayer(player, false);
                        rescue.ReconnectBy = null;
                    }
                    continue;
                }
                if (!IsFlying(player) || !_crew.TryGetFlyer(player, out var flyer) || flyer is not IRescueFlyer tank)
                {
                    continue;
                }
                if (tank.SilentSeconds >= SeatBook.HoldSeconds)
                {
                    FailPlayer(player, false);
                    continue;
                }

                if (rescue.SuffocationSeconds <= 0d && tank.TankOxygen <= 0d)
                {
                    _crewCheckpointDirty = true;
                    rescue.StartedThisStep = true;
                    rescue.SuffocationSeconds = _rescueSettings.SuffocationSeconds;
                    rescue.Recipient = null;
                }
                if (rescue.SuffocationSeconds > 0d && _waysHome.IsAtAirlock(flyer.RequestPosition))
                {
                    ReturnPlayer(player, flyer, false);
                    continue;
                }
                tank.ApplyRescueTimers((float)rescue.SuffocationSeconds, (float)rescue.ProtectionSeconds);
            }

            foreach (var (player, rescue) in _rescue)
            {
                if (rescue.Recipient is not { } recipient)
                {
                    continue;
                }
                if (!TryShare(player, recipient, out var donor, out var receiver))
                {
                    rescue.Recipient = null;
                    continue;
                }

                var from = (IRescueFlyer)donor;
                var to = (IRescueFlyer)receiver;
                var amount = CrewRescue.Transfer(from.TankOxygen, receiver.MaxOxygen - to.TankOxygen, seconds, _rescueSettings);
                if (amount > 0d && !from.IsOxygenInfinite)
                {
                    from.TankOxygen -= amount;
                    to.TankOxygen += amount;
                    rescue.HasGivenOxygen = true;
                    _rescue[recipient].HasReceivedOxygen = true;
                }
            }

            foreach (var (player, rescue) in _rescue)
            {
                if (!IsFlying(player))
                {
                    continue;
                }
                _crew.TryGetFlyer(player, out var flyer);
                var tank = flyer as IRescueFlyer;
                rescue.ProtectionSeconds = Math.Max(0d, rescue.ProtectionSeconds - seconds);
                if (rescue.SuffocationSeconds > 0d)
                {
                    if (tank != null && tank.TankOxygen >= Math.Min(_rescueSettings.RescueThreshold, flyer.MaxOxygen))
                    {
                        rescue.SuffocationSeconds = 0d;
                        rescue.ProtectionSeconds = _rescueSettings.ProtectionSeconds;
                        _crewCheckpointDirty = true;
                    }
                    else if (!rescue.HasReceivedOxygen && !rescue.StartedThisStep
                        && !(tank?.SilentSeconds > CrewOxygen.SilenceSeconds))
                    {
                        rescue.SuffocationSeconds = Math.Max(0d, rescue.SuffocationSeconds - seconds);
                        if (rescue.SuffocationSeconds <= 1e-6d)
                        {
                            rescue.SuffocationSeconds = 0d;
                            FailPlayer(player, true);
                        }
                    }
                }
                if (tank != null)
                {
                    tank.ApplyRescueTimers((float)rescue.SuffocationSeconds, (float)rescue.ProtectionSeconds);
                    rescue.ReadTank(flyer, _crew.Scene?.Id);
                }
                else
                {
                    var last = rescue.Snapshot;
                    rescue.Snapshot = new CrewOxygen(last.Oxygen, last.BottleRestoreLeft,
                        (float)rescue.SuffocationSeconds, (float)rescue.ProtectionSeconds, last.SceneId, last.Position);
                }
            }
        }

        private void ReturnPlayer(PlayerId player, IFlyer flyer, bool byBeacon)
        {
            _outOfOxygen.Remove(player);
            _returned[player] = flyer.Oxygen;
            _isRecalled |= byBeacon;
            if (byBeacon)
            {
                EventBus<RecallCompletedEvent>.Publish(new RecallCompletedEvent(flyer.Position));
            }
            CancelSharing(player);
            if (IsCrewTrip)
            {
                _crewCheckpointDirty = true;
                var rescue = _rescue[player];
                var report = NewCrewResult(TripOutcome.Returned);
                report.ByBeacon = byBeacon;
                _reports.Record(player, rescue.Profile, report);
                rescue.SuffocationSeconds = rescue.ProtectionSeconds = 0d;
                rescue.HasGivenOxygen = false;
                (flyer as IRescueFlyer)?.ApplyRescueTimers(0f, 0f);
                rescue.ReadTank(flyer, _crew.Scene?.Id);
                if (flyer is ICrewFlyer crewFlyer)
                {
                    crewFlyer.Board();
                }
            }
            if (_crew.IsLocal(player) && !IsNobodyStillOut())
            {
                _waysHome.Close();
                _crew.BoardLocal();
            }
        }

        private void FailPlayer(PlayerId player, bool hasSuffocated)
        {
            _crewCheckpointDirty = true;
            var profile = _rescue[player].Profile;
            if (_outOfOxygen.Add(player))
            {
                _reports.Record(player, profile, NewCrewResult(TripOutcome.OutOfOxygen), autoKeep: !hasSuffocated);
            }
            else
            {
                _reports.AutoKeep(profile);
            }
            CancelSharing(player);
            if (_crew.TryGetFlyer(player, out var flyer) && flyer is ICrewFlyer crewFlyer)
            {
                crewFlyer.Board();
            }
            if (_crew.IsLocal(player))
            {
                _waysHome.Close();
                _crew.BoardLocal();
            }
            if (hasSuffocated)
            {
                PublishSuffocated(player);
            }
        }

        private void PublishSuffocated(PlayerId player)
        {
            if (_suffocated.Add(player))
            {
                EventBus<PlayerSuffocatedEvent>.Publish(new PlayerSuffocatedEvent(player));
            }
        }

        // The shared outcome drives the world and travel. The host syncs each personal report separately.
        private void EndFollowed(TripOutcome outcome)
        {
            var result = new TripResult
            {
                Outcome = outcome, TripIndex = Current.TripIndex, Seconds = Elapsed, HasRescued = _hasRescued
            };
            if (!IsCrewTrip)
            {
                foreach (var player in _crew.Players)
                {
                    if (_crew.CargoOf(player) is { } cargo)
                    {
                        TripLoot.Record(result, cargo);
                    }
                }
            }

            IsWaitingForCrewReport = IsCrewTrip;
            Clear();
            _lastResult = result;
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
                foreach (var player in header.SuffocatedPlayers ?? Array.Empty<ulong>())
                {
                    PublishSuffocated(new PlayerId(player));
                }
                EndFollowed((TripOutcome)header.Outcome);
            }
            else if (Current != null && (!header.IsRunning || Current.TripIndex != header.TripIndex))
            {
                Clear();
            }
            if (!header.IsRunning)
            {
                if (header.EndedTripIndex == 0)
                {
                    _lastResult = null;
                    _reports.Clear();
                    IsWaitingForCrewReport = false;
                }
                else if (_lastResult?.TripIndex != header.EndedTripIndex)
                {
                    _lastResult = new TripResult
                    {
                        TripIndex = header.EndedTripIndex, Outcome = (TripOutcome)header.Outcome
                    };
                }
                return;
            }
            _tripIndex = header.TripIndex;
            Elapsed = header.Elapsed;
            if (Current == null)
            {
                _lastResult = null;
                _reports.Clear();
                IsWaitingForCrewReport = false;
                IsCrewTrip = header.IsCrewTrip;
                _soloPilot = new PlayerId(header.SoloPilot);
                _crew.FollowMap(header.IsFirstMap);
                _waysHome.BeginTrip();
                Current = new TripContext(header.TripIndex, header.Seed, (DayPhase)header.Phase, header.DepartureCrewCount);
                for (var i = 0; i < _participants.Count; i++)
                {
                    _participants[i].BeginTrip(Current);
                }
                EnterScene();
                if (!IsCrewTrip && !IsFlying(_crew.Session.LocalPlayer))
                {
                    _waysHome.Close();
                    _crew.BoardLocal();
                }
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
            _suffocated.Clear();
            _rescue.Clear();
            IsCrewTrip = false;
            _crewCheckpointDirty = false;
            _choiceSecondsRemaining = null;
            for (var i = 0; i < _participants.Count; i++)
            {
                _participants[i].EndTrip();
            }
        }
    }
}
