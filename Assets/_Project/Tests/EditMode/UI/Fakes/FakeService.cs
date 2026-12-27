using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeService : ITradeService
    {
        public ServiceKind Kind { get; set; }

        public ServiceTiming Timing => ServiceTiming.BeforeDelivery;

        public ServiceState State { get; set; }

        public bool IsNew { get; set; }

        public float Progress => 0f;

        public bool IsPaused => false;

        public float ZoneStart => 0f;

        public float ZoneEnd => 0f;

        public IReadOnlyList<ITradeLeak> Leaks => Array.Empty<ITradeLeak>();

        public int FaultyModule => 0;

        public int WrongModule => 0;

        public float Patience => 0f;

        public float PatienceMax => 0f;
    }
}
