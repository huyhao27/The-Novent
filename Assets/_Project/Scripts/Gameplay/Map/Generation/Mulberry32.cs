using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// The random stream the map design was tuned with; the maps of known seeds are checked against it. Everything
    /// outside map generation uses SeededRandom.
    /// </summary>
    public sealed class Mulberry32
    {
        private readonly uint _seed;
        private uint _state;

        public Mulberry32(uint seed)
        {
            _seed = seed;
            _state = seed;
        }

        /// <summary>Seed of a named stream.</summary>
        public static uint Hash(uint seed, string key)
        {
            const uint offset = 0x811C9DC5;
            const uint prime = 0x01000193;
            uint hash = offset;
            foreach (char c in $"{seed}:{key}")
            {
                hash = unchecked((hash ^ c) * prime);
            }

            return hash;
        }

        /// <summary>A stream that depends on the seed and the key only, not on how much was drawn so far.</summary>
        public Mulberry32 Fork(string key)
        {
            return new Mulberry32(Hash(_seed, key));
        }

        /// <summary>0 (included) to 1 (excluded).</summary>
        public double Next()
        {
            unchecked
            {
                _state += 0x6D2B79F5;
                uint t = _state;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public double Range(double min, double max)
        {
            return min + Next() * (max - min);
        }

        /// <summary>0 to count - 1.</summary>
        public int Index(int count)
        {
            return (int)Math.Floor(Next() * count);
        }

        /// <summary>Whole number, both ends included.</summary>
        public int Between(int min, int max)
        {
            return min + Index(max - min + 1);
        }

        public T Pick<T>(IReadOnlyList<T> list)
        {
            return list[Index(list.Count)];
        }

        /// <summary>Picks and removes, keeping the order of the rest.</summary>
        public T Take<T>(List<T> list)
        {
            int index = Index(list.Count);
            T item = list[index];
            list.RemoveAt(index);
            return item;
        }

        public int WeightedIndex<T>(IReadOnlyList<T> list, Func<T, double> weightOf)
        {
            double total = 0;
            for (int i = 0; i < list.Count; i++)
            {
                total += weightOf(list[i]);
            }

            double left = Next() * total;
            for (int i = 0; i < list.Count; i++)
            {
                left -= weightOf(list[i]);
                if (left < 0)
                {
                    return i;
                }
            }

            return list.Count - 1;
        }

        public T PickWeighted<T>(IReadOnlyList<T> list, Func<T, double> weightOf)
        {
            return list[WeightedIndex(list, weightOf)];
        }

        /// <summary>The whole part, plus one with the chance of the fraction.</summary>
        public int RoundByChance(double value)
        {
            double whole = Math.Floor(value);
            return (int)whole + (Next() < value - whole ? 1 : 0);
        }

        public List<T> Shuffled<T>(IEnumerable<T> list)
        {
            var shuffled = new List<T>(list);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Index(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            return shuffled;
        }
    }
}
