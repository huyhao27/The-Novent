using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>
    /// Decides what a ship asks for. Every kind is met once, in order, before chance decides. Draws from a
    /// stream of its own, so services never shift arrivals and orders.
    /// </summary>
    public sealed class ServiceMaker
    {
        private static readonly ServiceKind[] s_kinds = { ServiceKind.Recharge, ServiceKind.Hull, ServiceKind.Diagnosis };

        // After the first meetings, what a ship asks for once served follows what it bought (GD-183).
        private static readonly Dictionary<string, ServiceKind> s_afterSale = new()
        {
            { "CGO-101", ServiceKind.Hull }, { "CGO-115", ServiceKind.Hull }, { "CGO-116", ServiceKind.Recharge },
            { "CGO-161", ServiceKind.Diagnosis }, { "CGO-162", ServiceKind.Hull }, { "CGO-164", ServiceKind.Recharge }
        };

        private readonly SessionState _state;
        private readonly List<float> _offsets = new();

        public ServiceMaker(SessionState state)
        {
            _state = state;
        }

        /// <returns>Null when the product sold leads to no service.</returns>
        public ShipService Make(int dock, ServiceTiming timing, string productId)
        {
            var next = NextKind(timing, productId);
            if (next == null)
            {
                return null;
            }
            var kind = next.Value;
            _state.History.MarkSeen(kind);
            var service = new ShipService(kind, timing, _state.Balance.PostServicePatience, _state.History);
            switch (kind)
            {
                case ServiceKind.Recharge:
                    MoveZone(service);
                    break;
                case ServiceKind.Hull:
                    service.Leaks = Leaks(dock);
                    break;
                case ServiceKind.Diagnosis:
                    service.FaultyModule = 1 + Index(_state.Settings.Modules);
                    break;
            }
            return service;
        }

        public void MoveZone(ShipService service)
        {
            var range = _state.Settings.ChargeZoneMiddle;
            // Through decimal: the settings are floats, the edges are compared as doubles.
            var from = Exact(range.x);
            var middle = from + _state.ServiceRandom.Value() * (Exact(range.y) - from);
            var half = Exact(_state.Settings.ChargeZoneWidth) / 2d;
            service.ZoneFrom = middle - half;
            service.ZoneTo = middle + half;
        }

        public static double Exact(float setting)
        {
            return (double)(decimal)setting;
        }

        private ServiceKind? NextKind(ServiceTiming timing, string productId)
        {
            foreach (var kind in s_kinds)
            {
                if (!_state.History.HasSeen(kind))
                {
                    return kind;
                }
            }
            if (timing == ServiceTiming.BeforeDelivery)
            {
                return s_kinds[Index(s_kinds.Length)];
            }
            return s_afterSale.TryGetValue(productId, out var sold) ? sold : null;
        }

        private Leak[] Leaks(int dock)
        {
            var settings = _state.Settings;
            _offsets.Clear();
            _offsets.AddRange(settings.LeakOffsets);
            var count = settings.MinLeaks + Index(settings.MaxLeaks - settings.MinLeaks + 1);
            while (_offsets.Count > count)
            {
                _offsets.RemoveAt(Index(_offsets.Count));
            }
            var leaks = new Leak[_offsets.Count];
            for (var i = 0; i < leaks.Length; i++)
            {
                leaks[i] = new Leak(
                    _state.Layout.AtDockEdge(dock, _offsets[i], settings.LeakStandBeyond),
                    _state.Layout.AtDockEdge(dock, _offsets[i], settings.LeakMarkBeyond));
            }
            return leaks;
        }

        private int Index(int count)
        {
            return Math.Min(count - 1, (int)(_state.ServiceRandom.Value() * count));
        }
    }
}
