using System.Collections.Generic;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Which places light the picture and how much: one fades in while the other fades out.</summary>
    public sealed class PlaceBlend
    {
        private readonly List<Entry> _entries = new();

        public int Count => _entries.Count;

        /// <summary>Places seen side by side: each has its own weight as share and follows it at once.</summary>
        public bool IsSideBySide { get; set; }

        /// <summary>Call Aim for every wanted place, then Step.</summary>
        public void Aim(SceneLightDef place, float weight)
        {
            if (place == null || weight <= 0f)
            {
                return;
            }

            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Place == place)
                {
                    _entries[i] = new Entry { Place = place, Weight = _entries[i].Weight, Goal = weight };
                    return;
                }
            }

            _entries.Add(new Entry { Place = place, Goal = weight });
        }

        public void Step(float deltaTime, float seconds)
        {
            // Coming from another space there is nothing to fade from.
            var step = IsSideBySide || _entries.TrueForAll(entry => entry.Weight <= 0f) ? 1f : deltaTime / seconds;
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                entry.Weight = Mathf.MoveTowards(entry.Weight, entry.Goal, step);
                if (entry.Weight <= 0f && entry.Goal <= 0f)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                entry.Goal = 0f;
                _entries[i] = entry;
            }
        }

        /// <summary>Shares of all places add up to 1, unless they are side by side.</summary>
        public SceneLightDef Get(int index, out float share)
        {
            var total = 0f;
            for (var i = 0; i < _entries.Count; i++)
            {
                total += _entries[i].Weight;
            }

            total = IsSideBySide ? 1f : total;
            share = total > 0f ? _entries[index].Weight / total : 0f;
            return _entries[index].Place;
        }

        /// <summary>0 for a place that is not lit.</summary>
        public float WeightOf(SceneLightDef place)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Place == place)
                {
                    return _entries[i].Weight;
                }
            }

            return 0f;
        }

        public void Clear()
        {
            _entries.Clear();
        }

        private struct Entry
        {
            public SceneLightDef Place;
            public float Weight;
            public float Goal;
        }
    }
}
