using Novent.Core.Rng;

namespace Novent.Gameplay.Trade
{
    public sealed class SeededTradeRandom : ITradeRandom
    {
        private readonly SeededRandom _random;

        public SeededTradeRandom(SeededRandom random)
        {
            _random = random;
        }

        public double Value()
        {
            return _random.Value01();
        }
    }
}
