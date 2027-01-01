using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// A flyer's Oxy, both time and health. Counts in double: a step takes 0.02 from up to 450, and
    /// float rounding would add up to a visible error over a trip.
    /// </summary>
    public sealed class OxygenTank
    {
        // Leftovers of rounding count as empty.
        private const double Empty = 1e-6;

        private readonly PlayerId _owner;
        private readonly double[] _warnings;
        private readonly bool[] _isWarned;
        private readonly double _capacity;

        private double _current;
        private double _bottleRestoreLeft;

        public OxygenTank(PlayerId owner, float capacity, PlayerNumbers numbers)
        {
            _owner = owner;
            _capacity = capacity;
            _current = capacity;
            _bottleRestoreLeft = (double)capacity * numbers.BottleRestoreRatio;
            _warnings = new double[] { numbers.HalfWarningRatio, numbers.LowWarningRatio, numbers.CriticalWarningRatio };
            _isWarned = new bool[_warnings.Length];
        }

        public float Current => (float)_current;

        public double Exact { get => _current; set => _current = Math.Max(0d, Math.Min(value, _capacity)); }

        public void ApplySnapshot(float oxygen, float bottleRestoreLeft)
        {
            Exact = oxygen;
            _bottleRestoreLeft = bottleRestoreLeft;
            Drain(0d);
        }

        public float Capacity => (float)_capacity;

        public float BottleRestoreLeft => (float)_bottleRestoreLeft;

        public bool IsEmpty => _current <= 0.0;

        /// <summary>Dev cheat: nothing takes Oxy.</summary>
        public bool IsInfinite { get; set; }

        /// <summary>Takes Oxy and announces each warning level it falls to, once until refilled above it.</summary>
        public void Drain(double amount)
        {
            if (!IsInfinite)
            {
                _current -= amount;
                if (_current <= Empty)
                {
                    _current = 0.0;
                }
            }
            for (var i = 0; i < _warnings.Length; i++)
            {
                if (_current > _warnings[i] * _capacity + Empty)
                {
                    _isWarned[i] = false;
                }
                else if (!_isWarned[i])
                {
                    _isWarned[i] = true;
                    EventBus<OxygenWarningEvent>.Publish(new OxygenWarningEvent(_owner, i + 1));
                }
            }
        }

        /// <summary>Returns what was added.</summary>
        public float Restore(float amount)
        {
            var added = Math.Max(0.0, Math.Min(amount, _capacity - _current));
            _current += added;
            return (float)added;
        }

        /// <summary>Same, within what bottles may still give this trip.</summary>
        public float RestoreFromBottle(float amount)
        {
            var added = Restore((float)Math.Min(amount, _bottleRestoreLeft));
            _bottleRestoreLeft = Math.Max(0.0, _bottleRestoreLeft - added);
            return added;
        }
    }
}
