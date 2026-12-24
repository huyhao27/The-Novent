using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.UI.Hud
{
    /// <summary>
    /// A few toasts at a time. Saying the same thing again keeps the toast up instead of stacking it,
    /// and when there is no room a warning pushes out something less urgent.
    /// </summary>
    public sealed class NoticeQueue
    {
        private readonly List<Notice> _items = new();
        private readonly int _capacity;
        private readonly float _seconds;

        public NoticeQueue(int capacity, float seconds)
        {
            _capacity = Math.Max(1, capacity);
            _seconds = seconds;
        }

        /// <summary>Oldest first.</summary>
        public IReadOnlyList<Notice> Items => _items;

        public void Add(string text, NoticeKind kind)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            foreach (var item in _items)
            {
                if (item.Text == text)
                {
                    item.Kind = kind;
                    item.SecondsLeft = _seconds;
                    return;
                }
            }
            if (_items.Count == _capacity)
            {
                _items.RemoveAt(LeastUrgent());
            }
            _items.Add(new Notice { Text = text, Kind = kind, SecondsLeft = _seconds });
        }

        public void Clear()
        {
            _items.Clear();
        }

        /// <summary>True when a toast went away.</summary>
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

        private int LeastUrgent()
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Kind != NoticeKind.Warning)
                {
                    return i;
                }
            }
            return 0;
        }
    }
}
