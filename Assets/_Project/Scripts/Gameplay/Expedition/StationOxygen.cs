using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Expedition
{
    internal sealed class StationOxygen
    {
        private readonly Dictionary<string, double> _amounts = new();
        private readonly Dictionary<PlayerId, bool> _pumping = new();
        private readonly Dictionary<PlayerId, StationOxygenState> _synced = new();
        private readonly TripCrew _crew;
        private float _capacity;

        public StationOxygen(TripCrew crew, float pumpFullSeconds, float capacity)
        {
            _crew = crew;
            PumpFullSeconds = pumpFullSeconds;
            _capacity = capacity;
        }

        public float PumpFullSeconds { get; }
        public bool HasPumps => _pumping.Count > 0;

        public StationOxygenState Of(PlayerId player, bool isReadyToDepart = false)
        {
            if (!_crew.IsHost)
            {
                return _synced.TryGetValue(player, out var snapshot)
                    ? snapshot : new StationOxygenState(player, _capacity, _capacity, false);
            }
            var amount = _amounts.TryGetValue(_crew.ProfileOf(player), out var saved) ? saved : _capacity;
            return new StationOxygenState(player, (float)Math.Min(_capacity, amount), _capacity,
                _pumping.ContainsKey(player), isReadyToDepart && amount >= _capacity);
        }

        public void ApplySnapshot(IReadOnlyList<StationOxygenState> snapshot)
        {
            var changed = _synced.Count != snapshot.Count;
            foreach (var state in snapshot)
            {
                changed |= !_synced.TryGetValue(state.Player, out var previous)
                    || previous.IsFull != state.IsFull || previous.IsPumping != state.IsPumping
                    || previous.Capacity != state.Capacity || previous.IsReadyToDepart != state.IsReadyToDepart;
            }
            _synced.Clear();
            foreach (var state in snapshot)
            {
                _synced[state.Player] = state;
            }
            if (changed)
            {
                Announce();
            }
        }

        public void SetCapacity(float capacity)
        {
            if (capacity == _capacity)
            {
                return;
            }
            // The first upgrade must preserve even a full tank at its previous absolute amount.
            foreach (var player in _crew.Players)
            {
                _amounts.TryAdd(_crew.ProfileOf(player), _capacity);
            }
            _capacity = capacity;
            Announce();
        }

        public bool Start(PlayerId player, bool departWhenFull)
        {
            if (Of(player).IsFull || !_pumping.TryAdd(player, departWhenFull))
            {
                return false;
            }
            Announce();
            return true;
        }

        public bool Stop(PlayerId player)
        {
            if (!_pumping.Remove(player))
            {
                return false;
            }
            Announce();
            return true;
        }

        public void StopAll()
        {
            if (HasPumps)
            {
                _pumping.Clear();
                Announce();
            }
        }

        public bool Advance(PlayerId player, float seconds, out bool departWhenFull)
        {
            departWhenFull = false;
            if (!_pumping.TryGetValue(player, out var launch))
            {
                return false;
            }
            var key = _crew.ProfileOf(player);
            var amount = _amounts.TryGetValue(key, out var saved) ? saved : _capacity;
            amount += _capacity * (double)seconds / PumpFullSeconds;
            // Match web 164's full check while allowing for Unity's float simulation delta.
            var isFull = amount >= _capacity * (1d - 1e-6);
            _amounts[key] = isFull ? _capacity : amount;
            if (isFull)
            {
                _pumping.Remove(player);
                departWhenFull = launch;
                Announce();
            }
            return isFull;
        }

        public void RecordTripEnd(PlayerId player, float? remaining)
        {
            RecordTripEnd(_crew.ProfileOf(player), remaining ?? Of(player).Amount);
        }

        public void RecordTripEnd(string profile, float remaining)
        {
            _amounts[profile] = remaining;
            Announce();
        }

        public List<SavedOxygen> Capture()
        {
            var saved = new List<SavedOxygen>(_amounts.Count);
            foreach (var pair in _amounts)
            {
                saved.Add(new SavedOxygen { Profile = pair.Key, HasAmount = true, Amount = (float)pair.Value });
            }
            return saved;
        }

        public void Restore(List<SavedOxygen> saved, float capacity)
        {
            _pumping.Clear();
            _synced.Clear();
            _amounts.Clear();
            _capacity = capacity;
            if (saved != null)
            {
                foreach (var tank in saved)
                {
                    if (tank?.HasAmount == true && !string.IsNullOrEmpty(tank.Profile)
                        && tank.Amount >= 0f && !float.IsInfinity(tank.Amount))
                    {
                        _amounts[tank.Profile] = Math.Min(capacity, tank.Amount);
                    }
                }
            }
            Announce();
        }

        public static void Announce()
        {
            EventBus<StationOxygenChangedEvent>.Publish(new StationOxygenChangedEvent());
        }
    }
}
