using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class ShipService : ITradeService
    {
        private readonly TradeSaveData _history;

        /// <param name="history">Which kinds the crew has finished before.</param>
        public ShipService(ServiceKind kind, ServiceTiming timing, double patience, TradeSaveData history)
        {
            Kind = kind;
            Timing = timing;
            Left = patience;
            Max = patience;
            _history = history;
        }

        public ServiceKind Kind { get; }

        public ServiceTiming Timing { get; set; }

        public ServiceState State { get; set; }

        public double Left { get; set; }

        public double Max { get; }

        /// <summary>Seconds until the next try after a mistake.</summary>
        public double Pause { get; set; }

        public double Charge { get; set; }

        public double ZoneFrom { get; set; }

        public double ZoneTo { get; set; }

        public Leak[] Leaks { get; set; } = Array.Empty<Leak>();

        public int FaultyModule { get; set; }

        public int WrongModule { get; set; }

        public int SealedLeaks
        {
            get
            {
                var count = 0;
                foreach (var leak in Leaks)
                {
                    count += leak.IsSealed ? 1 : 0;
                }
                return count;
            }
        }

        public bool IsNew => !_history.HasFinished(Kind);

        public bool IsPaused => Pause > 0d;

        public float Progress => Leaks.Length > 0 ? (float)SealedLeaks / Leaks.Length : (float)Charge;

        public float ZoneStart => (float)ZoneFrom;

        public float ZoneEnd => (float)ZoneTo;

        public float Patience => (float)Left;

        public float PatienceMax => (float)Max;

        internal float DisplayAge { get; set; }

        public float DisplayPatience => DisplayAge > 0f
            ? (float)System.Math.Max(0d, System.Math.Min(Max, Left - DisplayAge)) : Patience;

        IReadOnlyList<ITradeLeak> ITradeService.Leaks => Leaks;
    }
}
