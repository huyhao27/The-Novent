using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>
    /// One open session: the host's authoritative state and the actions players may take on it.
    /// Callers check range; this class checks that the action makes sense.
    /// </summary>
    public sealed partial class TradeSession : ITradeSession
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;
        private readonly ServiceDesk _services;
        private readonly OrderDesk _orders;
        private readonly ShipSchedule _schedule;
        private readonly FabricatorLine _fabricator;
        private readonly WorkerHolds _workers = new();
        private readonly WorkerHolds _soundHolds = new();

        /// <param name="menu">Normalized lines.</param>
        /// <param name="fromStock">Finished products taken from storage; they start in the stash.</param>
        public TradeSession(SessionState state, IReadOnlyList<MenuLine> menu, IReadOnlyList<ItemAmount> fromStock, int players,
            int openingRank = 1)
        {
            _state = state;
            _services = new ServiceDesk(state);
            _orders = new OrderDesk(state, _services);
            OpeningRank = openingRank;
            _schedule = players > 0 ? new ShipSchedule(state, _orders, _services, players, openingRank) : null;
            _fabricator = new FabricatorLine(state);
            PotentialArrivals = _schedule?.PotentialArrivals ?? 0;

            foreach (var stocked in fromStock)
            {
                SessionState.Change(state.Stash, stocked.ItemId, stocked.Quantity);
            }
            foreach (var line in menu)
            {
                state.Menu.Add(new MenuItem(state.Catalog.Get(line.ProductKey), line.Quantity));
                state.Stash.TryGetValue(line.ProductKey, out var stocked);
                if (line.Quantity > stocked)
                {
                    SessionState.Change(state.Loaded, line.ProductKey, line.Quantity - stocked);
                }
            }
        }

        public TradeStage Stage => _state.Stage;

        public SessionState State => _state;

        public int OpeningRank { get; private set; }

        public int PotentialArrivals { get; private set; }

        public float Time => (float)_state.Time;

        public float Duration => (float)_state.Duration;

        private bool IsClockRunning => _state.HasInterpreter || !_state.IsTutorial
            || !Array.Exists(_state.Docks, dock => dock.Ship?.State == ShipState.Served);

        public bool IsArrivalClosed => !_state.IsPortBroken && _state.Time >= _state.Balance.ArrivalWindowEnd;

        public IReadOnlyList<ITradeMenuItem> Menu => _state.Menu;

        public IReadOnlyList<ITradeDock> Docks => _state.Docks;

        public IReadOnlyList<ITradeShip> Queue => _state.Queue;

        public IReadOnlyList<ITradeOrder> Orders => _state.Orders;

        public IReadOnlyList<string> Counter => _state.Counter;

        public IReadOnlyDictionary<string, int> Stash => _state.Stash;

        public IReadOnlyDictionary<string, int> Loaded => _state.Loaded;

        public string JobProductKey => _fabricator.Job?.Key;

        public float JobProgress => (float)Math.Min(1d, _fabricator.Progress);

        public int JobSlot => _fabricator.JobSlot;

        public TradeBlock Block => _fabricator.Block;

        public float Heat => (float)_fabricator.Heat;

        public float MaxHeat => (float)_state.Balance.MaxHeat;

        public float HeatWarning => (float)_state.Balance.HeatWarning;

        public bool IsOverheated => _fabricator.IsOverheated;

        public float Waste => (float)_state.Waste;

        public float WasteCapacity => (float)_state.Balance.WasteCapacity;

        public bool HasMaintenance => _state.HasMaintenance;

        public ITradeStats Stats => _state.Stats;

        public string Hand(PlayerId player)
        {
            return _state.Hand(player);
        }

        /// <summary>True when nothing more can happen (G62).</summary>
        public bool IsOver
        {
            get
            {
                if (_state.Time >= _state.Duration - Epsilon)
                {
                    return true;
                }
                foreach (var dock in _state.Docks)
                {
                    if (dock.Ship != null)
                    {
                        return false;
                    }
                }
                if (_state.IsTutorial)
                {
                    return _state.Stats.OrdersDelivered > 0;
                }
                // Temporary ships are called one at a time, so an empty port means nothing yet (G82).
                if ((!_state.IsTemporary && !_schedule.HasMoreArrivals && _state.Queue.Count == 0)
                    || _state.Time >= _state.Balance.LateOrderCutoff)
                {
                    return true;
                }
                foreach (var item in _state.Menu)
                {
                    if (item.Remaining > 0)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public void Step(float step)
        {
            if (_schedule == null)
            {
                return;
            }
            // The float step widened as is would drift from the table's thresholds over 300 s.
            var deltaTime = Math.Round((double)step, 6);
            // The clock stands still while the trader explains himself in pictures (GD-166).
            if (IsClockRunning)
            {
                _state.Time += deltaTime;
            }
            if (_state.Time >= _state.Duration - Epsilon)
            {
                return;
            }
            _workers.Step(deltaTime, _state, _fabricator, _services);
            _schedule.Step(deltaTime);
            _fabricator.Step(deltaTime);
        }

        /// <summary>
        /// The closest spot within reach. Open leaks of a hull being mended go before everything else: they
        /// lie next to spots that would hide them.
        /// </summary>
        public PortSpot Nearest(Vector2 position)
        {
            var best = default(PortSpot);
            var bestDistance = _state.Layout.InteractRange;
            foreach (var dock in _state.Docks)
            {
                var leaks = OpenLeaks(dock);
                for (var i = 0; i < leaks.Length; i++)
                {
                    var distance = Vector2.Distance(leaks[i].Stand, position);
                    if (!leaks[i].IsSealed && distance <= bestDistance)
                    {
                        best = new PortSpot(PortSpotKind.Dock, dock.Index, leaks[i].Stand, i);
                        bestDistance = distance;
                    }
                }
            }
            return best.Kind == PortSpotKind.None ? _state.Layout.Nearest(position) : best;
        }

        public bool IsInReach(Vector2 position, PortSpotKind kind, int index)
        {
            if (_state.Layout.IsInReach(position, kind, index))
            {
                return true;
            }
            if (kind != PortSpotKind.Dock || !IsDock(index))
            {
                return false;
            }
            // Whoever mends the hull at the end of a dock can also hand over its order.
            for (var i = 0; i < OpenLeaks(_state.Docks[index]).Length; i++)
            {
                if (IsLeakInReach(position, index, i))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsLeakInReach(Vector2 position, int dock, int leak)
        {
            if (!IsDock(dock))
            {
                return false;
            }
            var leaks = OpenLeaks(_state.Docks[dock]);
            return leak >= 0 && leak < leaks.Length && !leaks[leak].IsSealed
                && Vector2.Distance(leaks[leak].Stand, position) <= _state.Layout.InteractRange;
        }

        /// <summary>What a press or hold at this spot would do for the player, or null.</summary>
        public string ActionAt(PlayerId player, PortSpot spot)
        {
            var hand = _state.Hand(player);
            switch (spot.Kind)
            {
                case PortSpotKind.Counter:
                    if (hand == null)
                    {
                        return _state.Counter[spot.Index] != null ? TradeInteractionKinds.Take : null;
                    }
                    return _fabricator.IsSlotFree(spot.Index) ? TradeInteractionKinds.Put : null;
                case PortSpotKind.Stash:
                    return hand != null ? TradeInteractionKinds.Stash : null;
                case PortSpotKind.Waste:
                    return _state.HasMaintenance && _state.Waste > 0d ? TradeInteractionKinds.Dispose : null;
                case PortSpotKind.Cooling:
                    return _state.HasMaintenance && _fabricator.Heat > 0d ? TradeInteractionKinds.Cool : null;
                case PortSpotKind.Dock:
                    return DockAction(hand, _state.Docks[spot.Index], spot.Leak);
                default:
                    return null;
            }
        }

        public bool IsWorkingAt(TradeWork work, int dock = 0) =>
            work is TradeWork.WasteSound or TradeWork.HullSound
                ? _soundHolds.HasWorkerAt(work, dock) : _workers.HasWorkerAt(work, dock);

        internal void SetSoundHold(PlayerId player, TradeWork work, int dock, bool isActive)
        {
            _soundHolds.Stop(player, out _, out _);
            if (isActive)
            {
                _soundHolds.Start(player, work, dock);
            }
        }

        public bool Take(PlayerId player, int slot)
        {
            if (!IsSlot(slot) || _state.Hand(player) != null || _state.Counter[slot] == null)
            {
                return false;
            }
            _state.Hands[player] = _state.Counter[slot];
            _state.Counter[slot] = null;
            EventBus<TradeProductTakenEvent>.Publish(new TradeProductTakenEvent(slot));
            return true;
        }

        public bool Put(PlayerId player, int slot)
        {
            var hand = _state.Hand(player);
            if (!IsSlot(slot) || hand == null || !_fabricator.IsSlotFree(slot))
            {
                return false;
            }
            _state.Counter[slot] = hand;
            _state.Hands.Remove(player);
            return true;
        }

        public bool Stow(PlayerId player)
        {
            var hand = _state.Hand(player);
            if (hand == null)
            {
                return false;
            }
            SessionState.Change(_state.Stash, hand, 1);
            _state.Hands.Remove(player);
            return true;
        }

        public bool Deliver(PlayerId player, int dock)
        {
            return IsDock(dock) && _orders.Deliver(player, dock);
        }

        public bool Accept(int dock)
        {
            return IsDock(dock) && _services.Accept(_state.Docks[dock].Ship);
        }

        public bool Decline(int dock)
        {
            return IsDock(dock) && _services.Decline(_state.Docks[dock].Ship);
        }

        public bool SealLeak(int dock, int leak)
        {
            return IsDock(dock) && _services.Seal(_state.Docks[dock].Ship, leak);
        }

        /// <param name="module">1-based.</param>
        public bool PickModule(int dock, int module)
        {
            return IsDock(dock) && _services.PickModule(_state.Docks[dock].Ship, module);
        }

        public bool DisposeWaste()
        {
            if (!_state.HasMaintenance || _state.Waste <= 0d)
            {
                return false;
            }
            _state.Waste = Math.Max(0d, _state.Waste - _state.Balance.WasteRemovedPerCycle);
            _state.Stats.HasDisposedWaste = true;
            return true;
        }

        public bool ResetDock(int dock)
        {
            if (!IsDock(dock) || !_state.Docks[dock].NeedsReset)
            {
                return false;
            }
            _state.Docks[dock].NeedsReset = false;
            return true;
        }

        /// <param name="hasLeft">Stopped by walking off, not by letting go of the key.</param>
        public void SetWork(PlayerId player, TradeWork work, int dock, bool isActive, bool hasLeft = false)
        {
            if (isActive && _workers.IsHolding(player, work, dock))
            {
                return;
            }
            // Starting something else is walking off too.
            StopWork(player, hasLeft || isActive);
            if (isActive && (work == TradeWork.Cooling ? _state.HasMaintenance : IsDock(dock)))
            {
                _workers.Start(player, work, dock);
            }
        }

        /// <summary>Stops a departing player's work and returns their product unless their seat is held.</summary>
        public void Release(PlayerId player, bool keepProduct = false)
        {
            _soundHolds.Stop(player, out _, out _);
            StopWork(player, true);
            if (keepProduct || _state.Hand(player) == null)
            {
                return;
            }
            for (var i = 0; i < _state.Counter.Length; i++)
            {
                if (Put(player, i))
                {
                    return;
                }
            }
            Stow(player);
        }

        /// <summary>Everyone still carrying something; fills the list.</summary>
        public void Carriers(List<PlayerId> into)
        {
            into.Clear();
            foreach (var held in _state.Hands)
            {
                into.Add(held.Key);
            }
        }

        /// <summary>
        /// Ends the session (B14): open orders fail, the job counts as made, products go back and
        /// unused material is lost. Returns the part of the report the session knows.
        /// </summary>
        public TradeReport Close()
        {
            while (_state.Orders.Count > 0)
            {
                _orders.Fail(_state.Orders[0]);
            }
            var leftover = new Dictionary<string, int>(_state.Stash);
            foreach (var key in _state.Counter)
            {
                if (key != null)
                {
                    SessionState.Change(leftover, key, 1);
                }
            }
            foreach (var held in _state.Hands)
            {
                SessionState.Change(leftover, held.Value, 1);
            }
            if (_fabricator.Job != null)
            {
                SessionState.Change(leftover, _fabricator.Job.Key, 1);
            }

            var sold = new List<ItemAmount>();
            foreach (var item in _state.Menu)
            {
                if (item.Sold > 0)
                {
                    sold.Add(new ItemAmount(item.ProductKey, item.Sold));
                }
            }
            var stats = _state.Stats;
            var report = new TradeReport
            {
                Stage = _state.Stage,
                IsTemporary = _state.IsPortBroken,
                Goods = stats.Goods,
                Tips = stats.Tips,
                ServicePay = stats.ServicePay,
                Tally = stats.Tally,
                OrdersTaken = stats.OrdersTaken,
                OrdersDelivered = stats.OrdersDelivered,
                ShipsLeft = stats.ShipsLeft,
                ServicesAccepted = stats.ServicesAccepted,
                ServicesDone = stats.ServicesDone,
                Sold = sold,
                Leftover = ToAmounts(leftover),
                Lost = ToAmounts(_state.Loaded),
                ReputationChange = _state.IsPortBroken ? 0 : stats.ReputationChange,
                HasDisposedWaste = stats.HasDisposedWaste,
                HasCooled = stats.HasCooled,
                Cause = MainCause()
            };

            System.Array.Clear(_state.Counter, 0, _state.Counter.Length);
            _state.Stash.Clear();
            _state.Loaded.Clear();
            _state.Hands.Clear();
            _state.Queue.Clear();
            foreach (var dock in _state.Docks)
            {
                if (dock.Ship?.State == ShipState.Docking)
                {
                    dock.Ship.Item.Reserved--;
                }
                dock.Ship = null;
                dock.NeedsReset = false;
            }
            _fabricator.Clear();
            return report;
        }

        // Only the costliest stop is named, so the player knows why orders were lost (G63).
        private TextRef MainCause()
        {
            var stats = _state.Stats;
            var key = "trade.cause.heat";
            var seconds = stats.HeatStopSeconds;
            if (stats.WasteStopSeconds > seconds)
            {
                key = "trade.cause.waste";
                seconds = stats.WasteStopSeconds;
            }
            if (stats.CounterStopSeconds > seconds)
            {
                key = "trade.cause.counter";
                seconds = stats.CounterStopSeconds;
            }
            return seconds >= 1d ? new TextRef(key, (int)Math.Floor(seconds + 0.5d)) : default;
        }

        internal bool CanStartWork(TradeWork work, int dock)
        {
            return work == TradeWork.Cooling ? _state.HasMaintenance && Heat > 0f
                : IsDock(dock) && _state.Docks[dock].Ship?.Service is
                    { Kind: ServiceKind.Recharge, State: ServiceState.Accepted };
        }

        internal void Participants(List<PlayerId> into)
        {
            Carriers(into);
            _workers.AddPlayers(into);
            _soundHolds.AddPlayers(into);
        }

        internal void CheckWorkers(Func<PlayerId, PortSpotKind, int, bool> inReach)
        {
            _workers.Check((player, work, dock) =>
                inReach(player, work == TradeWork.Cooling ? PortSpotKind.Cooling : PortSpotKind.Dock, dock)
                && CanStartWork(work, dock), player => StopWork(player, true));
        }

        private void StopWork(PlayerId player, bool hasLeft)
        {
            if (_workers.Stop(player, out var work, out var dock) && work == TradeWork.Service)
            {
                _services.StopCharging(_state.Docks[dock].Ship, hasLeft);
            }
        }

        private static Leak[] OpenLeaks(Dock dock)
        {
            var service = dock.Ship?.Service;
            return service != null && service.State == ServiceState.Accepted ? service.Leaks : System.Array.Empty<Leak>();
        }

        private static string DockAction(string hand, Dock dock, int leak)
        {
            if (dock.NeedsReset)
            {
                return TradeInteractionKinds.Reset;
            }
            var ship = dock.Ship;
            if (ship == null)
            {
                return null;
            }
            if (ship.Order != null && hand == ship.Order.ProductKey)
            {
                return TradeInteractionKinds.Deliver;
            }
            switch (ship.Service?.State)
            {
                case ServiceState.Offered:
                    return TradeInteractionKinds.Accept;
                case ServiceState.Accepted:
                    return ship.Service.Kind == ServiceKind.Hull && leak == PortSpot.NoLeak ? null : TradeInteractionKinds.Service;
                default:
                    return null;
            }
        }

        private bool IsSlot(int slot)
        {
            return slot >= 0 && slot < _state.Counter.Length;
        }

        private bool IsDock(int dock)
        {
            return dock >= 0 && dock < _state.Docks.Length;
        }

        private static List<ItemAmount> ToAmounts(Dictionary<string, int> bag)
        {
            var list = new List<ItemAmount>(bag.Count);
            foreach (var pair in bag)
            {
                list.Add(new ItemAmount(pair.Key, pair.Value));
            }
            return list;
        }
    }
}
