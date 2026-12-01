using System;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.DevTools
{
    /// <summary>
    /// Host side of the cheat menu. Day cheats are applied here through the day cycle's sync entry
    /// (so clients get them like any day change); cheats on systems owned by other modules are
    /// handed to them as DevCheatEvent.
    /// </summary>
    public sealed class DevCheatHandler : IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly Func<ISyncedDayCycle> _day;

        public DevCheatHandler(IRequestChannel requests, Func<ISyncedDayCycle> day)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _day = day ?? throw new ArgumentNullException(nameof(day));
            _requests.Register<DevCheatRequest>(Handle);
        }

        public void Dispose()
        {
            _requests.Unregister<DevCheatRequest>(Handle);
        }

        public void Handle(PlayerId sender, DevCheatRequest request)
        {
            Debug.Log($"[DevTools] {sender}: {request.Cheat}");
            switch (request.Cheat)
            {
                case DevCheat.NextPhase:
                    AdvancePhase();
                    break;
                case DevCheat.NextDay:
                    WithDay(day => day.ApplySynced(day.Day + 1, DayPhase.Preparation, 0, false));
                    break;
                default:
                    if (EventBus<DevCheatEvent>.SubscriberCount == 0)
                    {
                        Debug.LogWarning($"[DevTools] {request.Cheat}: no installed module handles it yet.");
                    }
                    EventBus<DevCheatEvent>.Publish(new DevCheatEvent(sender, request));
                    break;
            }
        }

        // Walks the day forward one phase, ending a trip that is out; End of Day wraps to a new day.
        // Jumping to a trip phase counts that trip as taken, so after "next phase" into Trip 2 the
        // airlock stays shut — expected for a cheat, not a bug.
        private void AdvancePhase()
        {
            WithDay(day =>
            {
                if (day.Phase == DayPhase.EndOfDay)
                {
                    day.ApplySynced(day.Day + 1, DayPhase.Preparation, 0, false);
                    return;
                }
                var next = (DayPhase)((int)day.Phase + 1);
                var trips = next is DayPhase.Trip1 or DayPhase.Trip2 ? (int)next : day.TripsTaken;
                day.ApplySynced(day.Day, next, trips, false);
            });
        }

        private void WithDay(Action<ISyncedDayCycle> change)
        {
            var day = _day();
            if (day == null)
            {
                Debug.LogWarning("[DevTools] The DayCycle module is not installed.");
                return;
            }
            change(day);
        }
    }
}
