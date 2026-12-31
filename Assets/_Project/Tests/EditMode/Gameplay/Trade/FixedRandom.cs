using Novent.Gameplay.Trade;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>Always the same number: 0.5 means no spread, 0 means every chance happens.</summary>
    internal sealed class FixedRandom : ITradeRandom
    {
        public double Next = 0.5d;
        public int Calls { get; private set; }

        public double Value()
        {
            Calls++;
            return Next;
        }
    }
}
