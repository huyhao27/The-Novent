using System;
using System.Collections.Generic;

namespace Novent.UI.Hud
{
    /// <summary>What went into the bag in the last seconds; more of the same kind adds to its line.</summary>
    public sealed class PickupFeed
    {
        private readonly List<Pickup> _items = new();
        private readonly int _capacity;
        private readonly float _seconds;

        public PickupFeed(int capacity, float seconds)
        {
            _capacity = Math.Max(1, capacity);
            _seconds = seconds;
        }

        /// <summary>Latest last.</summary>
        public IReadOnlyList<Pickup> Items => _items;

        public void Add(string id, int quantity)
        {
            var index = _items.FindIndex(item => item.Id == id);
            var pickup = index < 0 ? new Pickup { Id = id } : _items[index];
            if (index >= 0)
            {
                _items.RemoveAt(index);
            }
            else if (_items.Count == _capacity)
            {
                _items.RemoveAt(0);
            }
            pickup.Quantity += quantity;
            pickup.SecondsLeft = _seconds;
            _items.Add(pickup);
        }

        public void Clear()
        {
            _items.Clear();
        }

        /// <summary>True when a line went away.</summary>
        public bool Tick(float deltaTime)
        {
            var hasChanged = false;
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                _items[i].SecondsLeft -= deltaTime;
                if (_items[i].SecondsLeft <= 0f)
                {
                    _items.RemoveAt(i);
                    hasChanged = true;
                }
            }
            return hasChanged;
        }
    }
}
