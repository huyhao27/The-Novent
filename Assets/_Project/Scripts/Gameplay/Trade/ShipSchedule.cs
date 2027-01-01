using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Arrivals, the outside queue, docking and departures (B4, B9.4).</summary>
    public sealed class ShipSchedule
    {
        private const double Epsilon = 1e-9;
        private const string Tikko = "TA01";
        private const string RegularShip = "TA02";
        private const string WreckTowing = "keo-xac";
        private const string IcePass = "deo-bang";
        private const string Family = "ca-nha";
        private const string Salvage = "nhat-vun";

        // G20b: choices retain the order of HAY_THIEU in web 164.
        private static readonly Dictionary<string, string[]> s_matchingProfiles = new()
        {
            { "CGO-101", new[] { Tikko, WreckTowing, Family } },
            { "CGO-115", new[] { Tikko, WreckTowing, Salvage } },
            { "CGO-116", new[] { IcePass, Salvage } },
            { "CGO-161", new[] { Tikko, Family } },
            { "CGO-162", new[] { WreckTowing, IcePass } },
            { "CGO-163", new[] { IcePass, Family } },
            { "CGO-164", new[] { IcePass, Salvage } }
        };

        private readonly SessionState _state;
        private readonly OrderDesk _orders;
        private readonly ServiceDesk _services;
        private readonly double[] _arrivals;
        private int _nextArrival;
        private int _lastShipId;

        public ShipSchedule(SessionState state, OrderDesk orders, ServiceDesk services, int players, int openingRank)
        {
            _state = state;
            _orders = orders;
            _services = services;
            _arrivals = state.IsTutorial ? new double[] { state.Settings.TutorialArrival }
                : state.IsTemporary ? Array.Empty<double>() : Arrivals(players, openingRank);
        }

        internal int PotentialArrivals => _arrivals.Length;

        public bool HasMoreArrivals => _nextArrival < _arrivals.Length;

        public void Step(double deltaTime)
        {
            Arrive();
            CallNext();
            DockQueued();
            ExpireQueued(deltaTime);
            foreach (var dock in _state.Docks)
            {
                if (dock.Ship != null)
                {
                    StepDocked(dock, deltaTime);
                }
            }
        }

        // One ship at a random moment of each equal slot: thin and busy stretches without pile-ups (G16).
        private double[] Arrivals(int players, int openingRank)
        {
            var balance = _state.Balance;
            var demand = players > 1
                ? balance.BaseCustomersAtRank(openingRank) * balance.CoopDemandMultiplier
                : balance.BaseCustomers;
            var count = (int)System.Math.Max(balance.DemandMinimum,
                System.Math.Floor(demand * _state.Spread(balance.DemandVariation) + 0.5d));
            var slot = balance.ArrivalWindowEnd / count;
            var times = new double[count];
            for (var i = 0; i < count; i++)
            {
                times[i] = (i + _state.Random.Value() * (i > 0 ? 1d : balance.FirstShipRatio)) * slot;
            }
            return times;
        }

        private void Arrive()
        {
            while (HasMoreArrivals && _arrivals[_nextArrival] <= _state.Time)
            {
                _nextArrival++;
                if (_state.Queue.Count >= _state.Balance.QueueCapacity)
                {
                    _state.Stats.ShipsLeft++;
                    continue;
                }
                var id = ++_lastShipId;
                Enqueue(id, _state.IsTutorial || id % _state.Settings.TraderEvery == 1);
            }
        }

        // The temporary port has no timetable: the next ship comes as soon as its berth is free (G82, G83).
        private void CallNext()
        {
            if (_state.IsTemporary && _state.TemporaryBerth.Ship == null && _state.Queue.Count == 0
                && _state.Time < _state.Balance.LateOrderCutoff && _orders.HasPortion)
            {
                var id = ++_lastShipId;
                Enqueue(id, id == 1);
            }
        }

        private void Enqueue(int id, bool isTrader)
        {
            _state.Queue.Add(new Ship(id, isTrader ? _state.Balance.TutorialShip : _state.Settings.RegularShipType));
        }

        private void DockQueued()
        {
            foreach (var dock in _state.Docks)
            {
                if (dock.IsClosed || dock.Ship != null || dock.NeedsReset || _state.Queue.Count == 0
                    || _state.Time >= _state.Balance.LateOrderCutoff)
                {
                    continue;
                }
                var item = _orders.Pick();
                if (item == null)
                {
                    break;
                }
                item.Reserved++;
                var ship = _state.Queue[0];
                _state.Queue.RemoveAt(0);
                ship.Item = item;
                ChooseProfile(ship);
                ship.State = ShipState.Docking;
                ship.Timer = _state.Balance.DockingDuration;
                ship.Dock = dock.Index;
                dock.Ship = ship;
            }
        }

        private void ChooseProfile(Ship ship)
        {
            if (ship.TypeId != Tikko && ship.TypeId != RegularShip)
            {
                return;
            }
            if (_state.IsPortBroken)
            {
                ship.ProfessionId = ship.TypeId == RegularShip ? WreckTowing : null;
                return;
            }

            // Dock ownership starts on approach and lasts through undocking.
            var hasTikko = Array.Exists(_state.Docks, dock => dock.Ship?.TypeId == Tikko);
            if (!s_matchingProfiles.TryGetValue(ship.Item.Product.ProductId, out var profiles))
            {
                ship.TypeId = hasTikko ? RegularShip : ship.TypeId;
                return;
            }
            var first = hasTikko && profiles[0] == Tikko ? 1 : 0;
            var count = profiles.Length - first;
            var index = Math.Min(count - 1, (int)(_state.ProfessionRandom.Value() * count));
            var profile = profiles[first + index];
            ship.TypeId = profile == Tikko ? Tikko : RegularShip;
            ship.ProfessionId = profile == Tikko ? null : profile;
        }

        private void ExpireQueued(double deltaTime)
        {
            for (var i = _state.Queue.Count - 1; i >= 0; i--)
            {
                var ship = _state.Queue[i];
                ship.Waited += deltaTime;
                if (ship.Waited >= _state.Balance.QueueTimeout)
                {
                    _state.Queue.RemoveAt(i);
                    _state.Stats.ShipsLeft++;
                }
            }
        }

        private void StepDocked(Dock dock, double deltaTime)
        {
            var ship = dock.Ship;
            _services.StepPause(ship, deltaTime);
            switch (ship.State)
            {
                case ShipState.Docking:
                    ship.Timer -= deltaTime;
                    if (ship.Timer <= Epsilon)
                    {
                        _orders.Place(ship, dock.Index);
                    }
                    break;
                case ShipState.Waiting:
                    _orders.Wait(ship, deltaTime);
                    break;
                case ShipState.Served when ship.Service != null:
                    _services.Wait(ship, deltaTime);
                    break;
                case ShipState.Served:
                    ship.Timer -= deltaTime;
                    if (ship.Timer <= Epsilon)
                    {
                        _services.Leave(ship);
                    }
                    break;
                case ShipState.Undocking:
                    ship.Timer -= deltaTime;
                    if (ship.Timer > Epsilon)
                    {
                        break;
                    }
                    dock.Ship = null;
                    if (_state.HasServices && _state.Random.Value() < _state.Balance.ResetChance)
                    {
                        dock.NeedsReset = true;
                    }
                    break;
            }
        }
    }
}
