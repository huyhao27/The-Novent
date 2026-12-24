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
    public sealed class ExpeditionService : IExpedition, ISimulationSystem, IDisposable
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

        private readonly List<ITripParticipant> _participants = new();
        private readonly HashSet<PlayerId> _outOfOxygen = new();
        private int _tripIndex;
        private bool _isReturning;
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
            TripCrew crew)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _day = day ?? throw new ArgumentNullException(nameof(day));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _loot = loot ?? throw new ArgumentNullException(nameof(loot));
            _waysHome = waysHome ?? throw new ArgumentNullException(nameof(waysHome));
            _crew = crew ?? throw new ArgumentNullException(nameof(crew));
            _firstTripSeed = FirstTripSeed(content);

            _requests.Register<StartTripRequest>(HandleStart);
            _requests.Register<EndTripRequest>(HandleEnd);
            _requests.Register<KeepItemRequest>(HandleKeep);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleSceneChanged);
            EventBus<OxygenDepletedEvent>.Subscribe(HandleOxygenDepleted);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<PodDeliveredEvent>.Subscribe(HandlePodDelivered);
        }

        public TripContext Current { get; private set; }

        public float Elapsed { get; private set; }

        public TripResult LastResult { get; private set; }

        public int Order => SimulationOrder.Expedition;

        public bool IsRunning => Current != null;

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
            return _day.Phase == DayPhase.Evening && !_story.HasReached(GameIds.MilestoneFirstOrder)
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

        /// <summary>
        /// Trips end here, after every other system of the step: ending one inside the player's or the
        /// interaction's step would pull the map away from systems still using it. Getting home beats
        /// running out of Oxy in the same step.
        /// </summary>
        public void Step(float deltaTime)
        {
            Elapsed += deltaTime;
            if (_crew.TryGetLocalPosition(out var position))
            {
                _waysHome.Track(position);
            }
            if (_isReturning)
            {
                End(TripOutcome.Returned);
            }
            else if (_outOfOxygen.Count > 0 && IsEveryoneOutOfOxygen())
            {
                End(TripOutcome.OutOfOxygen);
            }
        }

        public ExpeditionSaveData Capture()
        {
            return new ExpeditionSaveData
            {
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
            _tripIndex = data?.TripIndex ?? 0;
            LastResult = data == null || data.LastResult.Outcome == TripOutcome.None ? null : data.LastResult;
            if (LastResult != null)
            {
                // JsonUtility writes a missing text as "".
                LastResult.KeptItemId = NullIfEmpty(LastResult.KeptItemId);
                LastResult.KeptSpecimenId = NullIfEmpty(LastResult.KeptSpecimenId);
            }
            if (data is { IsTripRunning: true })
            {
                LastResult = new TripResult { Outcome = TripOutcome.Abandoned, TripIndex = _tripIndex };
                _day.CompletePhase();
                EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(
                    new TextRef("expedition.abandoned", new TextRef("daycycle.phase." + _day.Phase)), NoticeKind.Warning));
            }
        }

        public void Dispose()
        {
            _requests.Unregister<StartTripRequest>(HandleStart);
            _requests.Unregister<EndTripRequest>(HandleEnd);
            _requests.Unregister<KeepItemRequest>(HandleKeep);
            EventBus<TripSceneChangedEvent>.Unsubscribe(HandleSceneChanged);
            EventBus<OxygenDepletedEvent>.Unsubscribe(HandleOxygenDepleted);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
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

        private void HandleStart(PlayerId sender, StartTripRequest request)
        {
            if (!CheckDepart().IsOk)
            {
                return;
            }
            _tripIndex++;
            LastResult = null;
            Elapsed = 0f;
            _isReturning = false;
            _outOfOxygen.Clear();
            foreach (var player in _crew.Players)
            {
                _equipment.PackBottles(player);
            }
            Current = new TripContext(_tripIndex, TripSeed.For(_crew.WorldSeed, _tripIndex, _firstTripSeed), _day.Phase);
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
                    _isReturning |= _crew.TryGetPosition(sender, out var position) && _waysHome.IsAtExit(position);
                    break;
                case TripOutcome.OutOfOxygen:
                    _outOfOxygen.Add(sender);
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

        private void HandleDayStarted(DayStartedEvent e)
        {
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

        private bool IsEveryoneOutOfOxygen()
        {
            var players = _crew.Players;
            for (var i = 0; i < players.Count; i++)
            {
                if (!_outOfOxygen.Contains(players[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private void End(TripOutcome outcome)
        {
            var result = new TripResult { Outcome = outcome, TripIndex = _tripIndex, Seconds = Elapsed, HasRescued = _hasRescued };
            var players = _crew.Players;
            var bottlesLeft = new int[players.Count];
            for (var i = 0; i < players.Count; i++)
            {
                var cargo = _crew.CargoOf(players[i]);
                if (cargo != null)
                {
                    TripLoot.Record(result, cargo);
                    bottlesLeft[i] = outcome == TripOutcome.Returned ? cargo.Bottles : 0;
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

        private void Clear()
        {
            Current = null;
            _hasRescued = false;
            _isReturning = false;
            _outOfOxygen.Clear();
            for (var i = 0; i < _participants.Count; i++)
            {
                _participants[i].EndTrip();
            }
        }
    }
}
