using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Arrivals, the outside queue, docking and departures (B4, B9.4).</summary>
    public sealed class ShipSchedule
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;
        private readonly OrderDesk _orders;
        private readonly ServiceDesk _services;
        private readonly double[] _arrivals;
        private int _nextArrival;
        private int _lastShipId;

        public ShipSchedule(SessionState state, OrderDesk orders, ServiceDesk services, int players)
        {
            _state = state;
            _orders = orders;
            _services = services;
            _arrivals = state.IsTutorial ? new double[] { state.Settings.TutorialArrival } : Arrivals(players);
        }

        public bool HasMoreArrivals => _nextArrival < _arrivals.Length;

        public void Step(double deltaTime)
        {
            Arrive();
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
        private double[] Arrivals(int players)
        {
            var balance = _state.Balance;
            var demand = balance.BaseCustomers * (players > 1 ? balance.CoopDemandMultiplier : 1d);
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
                var isTrader = _state.IsTutorial || id % _state.Settings.TraderEvery == 1;
                _state.Queue.Add(new Ship(id, isTrader ? _state.Balance.TutorialShip : _state.Settings.RegularShipType));
            }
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
                ship.State = ShipState.Docking;
                ship.Timer = _state.Balance.DockingDuration;
                ship.Dock = dock.Index;
                dock.Ship = ship;
            }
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
