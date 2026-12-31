using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.UI.Fakes
{
    /// <summary>A dock that is also the ship lying in it.</summary>
    internal sealed class FakeDock : ITradeDock, ITradeShip
    {
        public bool HasShip;

        public int Index { get; set; }

        public ITradeShip Ship => HasShip ? this : null;

        public bool IsClosed { get; set; }

        public bool NeedsReset { get; set; }

        public int Id => Index;

        public string TypeId => "TA01";

        public ShipState State => ShipState.Waiting;

        public float TimeLeft => 0f;

        public ITradeOrder Order => null;

        public ITradeService Service { get; set; }
    }
}
