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
    /// Host side of the cheat menu. Day cheats are applied here through the day cycle's host
    /// entry (so clients get them like any day change); cheats on systems owned by other modules are
    /// handed to them as DevCheatEvent.
    /// </summary>
    public sealed class DevCheatHandler : IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly Func<IDayCycleAuthority> _day;

        public DevCheatHandler(IRequestChannel requests, Func<IDayCycleAuthority> day)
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
                    WithDay(day => day.Set(day.Day + 1, DayPhase.Morning));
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

        private void AdvancePhase()
        {
            WithDay(day =>
            {
                if (day.Phase == DayPhase.Sleep)
                {
                    day.Set(day.Day + 1, DayPhase.Morning);
                    return;
                }
                day.Set(day.Day, day.Phase + 1);
            });
        }

        private void WithDay(Action<IDayCycleAuthority> change)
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
