using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>The fabricator: covers orders from stock or makes them, one job at a time, with heat (B6, B9.3).</summary>
    public sealed class FabricatorLine
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;
        private readonly Dictionary<string, int> _covered = new();

        public FabricatorLine(SessionState state)
        {
            _state = state;
        }

        public TradeProduct Job { get; private set; }

        public double Progress { get; private set; }

        public int JobSlot { get; private set; } = -1;

        public TradeBlock Block { get; private set; }

        public double Heat { get; private set; }

        public bool IsOverheated { get; private set; }

        /// <summary>A counter slot a player may put a product on.</summary>
        public bool IsSlotFree(int slot)
        {
            return _state.Counter[slot] == null && JobSlot != slot;
        }

        internal void ApplyView(string key, float progress, int slot, TradeBlock block, float heat, bool isOverheated)
        {
            Job = key == null ? null : _state.Catalog.Get(key);
            Progress = progress;
            JobSlot = slot;
            Block = block;
            Heat = heat;
            IsOverheated = isOverheated;
        }

        public void Cool(double deltaTime)
        {
            if (Heat <= 0d)
            {
                return;
            }
            Heat = System.Math.Max(0d, Heat - _state.Balance.ManualCooling * deltaTime);
            _state.Stats.HasCooled = true;
        }

        public void Step(double deltaTime)
        {
            var next = CoverOrders();
            Block = TradeBlock.None;
            if (Job == null && next != null)
            {
                Start(next, deltaTime);
            }
            Run(deltaTime);
        }

        /// <summary>Forgets the job; the caller has already counted it as made (G59).</summary>
        public void Clear()
        {
            Job = null;
            JobSlot = -1;
            Progress = 0d;
            Block = TradeBlock.None;
        }

        // Oldest order first: counter, hands, the job, then the stash; the first uncovered one is made next (G25).
        private TradeProduct CoverOrders()
        {
            _covered.Clear();
            foreach (var key in _state.Counter)
            {
                if (key != null)
                {
                    SessionState.Change(_covered, key, 1);
                }
            }
            foreach (var held in _state.Hands)
            {
                SessionState.Change(_covered, held.Value, 1);
            }
            if (Job != null)
            {
                SessionState.Change(_covered, Job.Key, 1);
            }
            TradeProduct next = null;
            foreach (var order in _state.Orders)
            {
                var key = order.ProductKey;
                if (_covered.ContainsKey(key))
                {
                    SessionState.Change(_covered, key, -1);
                    continue;
                }
                var free = FreeSlot();
                if (free >= 0 && _state.Stash.ContainsKey(key))
                {
                    SessionState.Change(_state.Stash, key, -1);
                    _state.Counter[free] = key;
                    continue;
                }
                if (next == null && _state.Loaded.ContainsKey(key))
                {
                    next = order.Item.Product;
                }
            }
            return next;
        }

        private void Start(TradeProduct product, double deltaTime)
        {
            var slot = System.Array.IndexOf(_state.Counter, null);
            if (slot < 0)
            {
                Block |= TradeBlock.CounterFull;
                _state.Stats.CounterStopSeconds += deltaTime;
            }
            if (_state.HasMaintenance && _state.Waste + product.Waste > _state.Balance.WasteCapacity)
            {
                Block |= TradeBlock.WasteFull;
                _state.Stats.WasteStopSeconds += deltaTime;
            }
            if (Block != TradeBlock.None)
            {
                return;
            }
            SessionState.Change(_state.Loaded, product.Key, -1);
            Job = product;
            JobSlot = slot;
            Progress = 0d;
        }

        private void Run(double deltaTime)
        {
            var balance = _state.Balance;
            var isHot = _state.HasMaintenance;
            if (isHot && IsOverheated && Heat <= balance.ResumeHeat)
            {
                IsOverheated = false;
            }
            var isRunning = Job != null && !IsOverheated;
            if (Job != null && IsOverheated)
            {
                Block |= TradeBlock.Overheated;
                _state.Stats.HeatStopSeconds += deltaTime;
            }
            if (isRunning)
            {
                var speed = isHot && Heat >= balance.HeatWarning ? balance.HeatSlowFactor : 1d;
                Progress += deltaTime * speed / Job.Seconds;
                if (Progress >= 1d - Epsilon)
                {
                    Finish();
                }
            }
            if (!isHot)
            {
                return;
            }
            var rate = isRunning ? balance.HeatGain : -balance.PassiveCooling;
            Heat = System.Math.Max(0d, System.Math.Min(balance.MaxHeat, Heat + rate * deltaTime));
            if (Heat >= balance.OverheatThreshold - Epsilon)
            {
                IsOverheated = true;
            }
        }

        private void Finish()
        {
            var slot = _state.Counter[JobSlot] == null ? JobSlot : System.Array.IndexOf(_state.Counter, null);
            if (slot >= 0)
            {
                _state.Counter[slot] = Job.Key;
            }
            else
            {
                SessionState.Change(_state.Stash, Job.Key, 1);
            }
            if (_state.HasMaintenance)
            {
                _state.Waste = System.Math.Min(_state.Balance.WasteCapacity, _state.Waste + Job.Waste);
            }
            Job = null;
            JobSlot = -1;
            Progress = 0d;
        }

        private int FreeSlot()
        {
            for (var i = 0; i < _state.Counter.Length; i++)
            {
                if (IsSlotFree(i))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
