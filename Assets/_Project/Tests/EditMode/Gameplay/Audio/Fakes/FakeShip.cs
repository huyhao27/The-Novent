using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>A ship and its order.</summary>
    internal sealed class FakeShip : ITradeShip, ITradeOrder
    {
        public int Id => 7;

        public string TypeId { get; set; } = "TA01";

        public ShipState State { get; set; }

        public float TimeLeft => 0f;

        public ITradeOrder Order => this;

        public ITradeService Service => null;

        public int Dock => 0;

        public string ProductKey => "CGO-1";

        public float Patience { get; set; } = 100f;

        public float PatienceMax => 100f;
    }
}
