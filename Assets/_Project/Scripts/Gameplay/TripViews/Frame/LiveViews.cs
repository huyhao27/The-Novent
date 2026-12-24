using System;
using System.Collections.Generic;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Views of things that come and go: one is made the first time an id is drawn and given back in the
    /// first frame that does not draw it.
    /// </summary>
    public sealed class LiveViews<TKey, TView>
    {
        private readonly Dictionary<TKey, Entry> _entries = new();
        private readonly List<TKey> _gone = new();
        private readonly Func<TKey, TView> _create;
        private readonly Action<TView> _release;
        private int _frame;

        public LiveViews(Func<TKey, TView> create, Action<TView> release)
        {
            _create = create;
            _release = release;
        }

        public int Count => _entries.Count;

        public void Begin()
        {
            _frame++;
        }

        public TView Use(TKey key)
        {
            if (!_entries.TryGetValue(key, out var entry))
            {
                _entries[key] = entry = new Entry { View = _create(key) };
            }
            entry.Frame = _frame;
            return entry.View;
        }

        public bool TryGet(TKey key, out TView view)
        {
            var isFound = _entries.TryGetValue(key, out var entry);
            view = isFound ? entry.View : default;
            return isFound;
        }

        public void End()
        {
            foreach (var pair in _entries)
            {
                if (pair.Value.Frame != _frame)
                {
                    _gone.Add(pair.Key);
                }
            }
            for (var i = 0; i < _gone.Count; i++)
            {
                _release(_entries[_gone[i]].View);
                _entries.Remove(_gone[i]);
            }
            _gone.Clear();
        }

        public void Clear()
        {
            foreach (var pair in _entries)
            {
                _release(pair.Value.View);
            }
            _entries.Clear();
        }

        private sealed class Entry
        {
            public TView View;
            public int Frame;
        }
    }
}
