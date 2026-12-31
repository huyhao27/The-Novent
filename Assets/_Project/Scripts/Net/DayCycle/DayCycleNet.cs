using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Unity.Netcode;
using UnityEngine;

namespace Novent.Net.DayCycle
{
    /// <summary>
    /// Mirrors the host's day to every client through one NetworkVariable, so a client that joins
    /// late receives the current day and phase with its first sync. Lives on the world-state object
    /// the launcher spawns on the host.
    /// </summary>
    public sealed class DayCycleNet : NetworkBehaviour
    {
        private readonly NetworkVariable<DayStateData> _state = new(new DayStateData { Day = 1 });
        private ISyncedDayCycle _day;

        public override void OnNetworkSpawn()
        {
            if (!Services.TryGet(out _day))
            {
                Debug.LogWarning("DayCycleNet: the DayCycle module is not installed; the day is not synced.");
                return;
            }
            if (IsServer)
            {
                EventBus<DayPhaseChangedEvent>.Subscribe(HandleDayChanged);
                Write();
                return;
            }
            _state.OnValueChanged += HandleStateChanged;
            var snapshot = _state.Value;
            Debug.Log($"[Net] Day snapshot from host: day {snapshot.Day}, {(DayPhase)snapshot.Phase}, trips {snapshot.TripsTaken}");
            _day.Restore(snapshot.Day, (DayPhase)snapshot.Phase, snapshot.TripsTaken, snapshot.IsTripActive);
        }

        public override void OnNetworkDespawn()
        {
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandleDayChanged);
            _state.OnValueChanged -= HandleStateChanged;
        }

        private void HandleDayChanged(DayPhaseChangedEvent e)
        {
            Write();
        }

        private void Write()
        {
            _state.Value = new DayStateData
            {
                Day = _day.Day,
                Phase = (int)_day.Phase,
                TripsTaken = _day.TripsTaken,
                IsTripActive = _day.IsTripActive
            };
        }

        private void HandleStateChanged(DayStateData previous, DayStateData current)
        {
            Push(current);
        }

        private void Push(DayStateData state)
        {
            Debug.Log($"[Net] Day synced from host: day {state.Day}, {(DayPhase)state.Phase}, trips {state.TripsTaken}, out {state.IsTripActive}");
            _day.ApplySynced(state.Day, (DayPhase)state.Phase, state.TripsTaken, state.IsTripActive);
        }
    }
}
