using Novent.Gameplay.Trade;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>The design demo's generator, so a scripted session can be compared with its totals.</summary>
    internal sealed class Mulberry32 : ITradeRandom
    {
        private uint _state;

        public Mulberry32(uint seed)
        {
            _state = seed;
        }

        public static Mulberry32 ForDay(uint worldSeed, int day)
        {
            unchecked
            {
                var hash = 0x811C9DC5u;
                foreach (var c in $"{worldSeed}:trade:{day}")
                {
                    hash = (hash ^ c) * 0x01000193u;
                }
                return new Mulberry32(hash);
            }
        }

        public double Value()
        {
            unchecked
            {
                _state += 0x6D2B79F5u;
                var t = _state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296d;
            }
        }
    }
}
