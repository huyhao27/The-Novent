using System;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Station;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>
    /// Morning and afternoon hold one trip each, the evening a trade session or a night trip, then
    /// sleep. The morning cannot be skipped, so every day has at least one trip.
    /// </summary>
    public sealed class DayCycleService : ISyncedDayCycle, IDayCycleAuthority, IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly IStationAccess _access;

        public DayCycleService(IRequestChannel requests, IStationAccess access)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _requests.Register<SkipPhaseRequest>(HandleSkip);
            _requests.Register<SleepRequest>(HandleSleep);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoomRepaired);
        }

        public int Day { get; private set; } = 1;

        public Func<bool> TryQueueBeforeSleep { get; set; }

        public Func<bool> NeedsCrewVote { get; set; }

        public DayPhase Phase { get; private set; }

        public Verdict CheckSkip()
        {
            var access = _access.CheckInside();
            if (!access.IsOk)
            {
                return access;
            }
            return Phase switch
            {
                DayPhase.Morning => Verdict.No("daycycle.no-morning-skip"),
                DayPhase.Sleep => Verdict.No("daycycle.time-to-sleep"),
                _ => Verdict.Ok
            };
        }

        public Verdict CheckSleep()
        {
            return CheckSleep(_access.CheckInside());
        }

        private Verdict CheckSleep(Verdict access)
        {
            if (!access.IsOk)
            {
                return access;
            }
            return Phase is DayPhase.Evening or DayPhase.Sleep ? Verdict.Ok : Verdict.No("daycycle.not-evening");
        }

        public void CompletePhase()
        {
            if (Phase == DayPhase.Sleep)
            {
                return;
            }
            Set(Day, Phase + 1);
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        public void Set(int day, DayPhase phase)
        {
            ApplySynced(day, phase);
        }

        public void ApplySynced(int day, DayPhase phase)
        {
            var isNewDay = day > Day;
            Restore(day, phase);
            if (isNewDay)
            {
                EventBus<DayStartedEvent>.Publish(new DayStartedEvent(day));
            }
        }

        public void Restore(int day, DayPhase phase)
        {
            Day = Math.Max(1, day);
            Phase = phase;
            EventBus<DayPhaseChangedEvent>.Publish(new DayPhaseChangedEvent(Day, Phase));
        }

        public DayCycleSaveData Capture()
        {
            return new DayCycleSaveData { Day = Day, Phase = Phase };
        }

        /// <param name="data">Null for a new world: the first morning.</param>
        public void Restore(DayCycleSaveData data)
        {
            data ??= new DayCycleSaveData();
            Restore(data.Day, data.Phase);
        }

        public void Dispose()
        {
            _requests.Unregister<SkipPhaseRequest>(HandleSkip);
            _requests.Unregister<SleepRequest>(HandleSleep);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoomRepaired);
        }

        // Repairing the mooring takes the rest of the day: the trader calls that same evening (T9b).
        private void HandleRoomRepaired(RoomRepairedEvent e)
        {
            if (e.RoomId == GameIds.RoomMooring && Phase is DayPhase.Morning or DayPhase.Afternoon)
            {
                Set(Day, DayPhase.Evening);
            }
        }

        private void HandleSkip(PlayerId sender, SkipPhaseRequest request)
        {
            if (request.Day == Day && request.Phase == Phase && CheckSkip().IsOk
                && !(Phase == DayPhase.Evening && NeedsCrewVote?.Invoke() == true))
            {
                CompletePhase();
            }
        }

        private void HandleSleep(PlayerId sender, SleepRequest request)
        {
            if (NeedsCrewVote?.Invoke() != true
                && StationDenial.IsAllowed(sender, CheckSleep(_access.CheckInside(sender, StationRooms.CryoPods))))
            {
                CompleteSleep();
            }
        }

        public void CompleteSleep()
        {
            if (CheckSleep().IsOk && TryQueueBeforeSleep?.Invoke() != true)
            {
                Set(Day + 1, DayPhase.Morning);
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }
    }
}
