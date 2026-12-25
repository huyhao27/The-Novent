using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The counter slots with the finished products on them, and the stash beside.</summary>
    public sealed class CounterView
    {
        private const string CounterId = "PORT_Counter";
        private const string StashId = "PORT_StashShelf";

        // Products stand on the slot's picture, so they must win against it.
        private const float OnTop = 0.4f;

        private readonly GoodsView[] _goods;
        private readonly NumberLabel _stash;

        public CounterView(PortKit kit, IPortLayout layout)
        {
            var settings = kit.Settings;
            _goods = new GoodsView[layout.CounterSlots];
            for (var i = 0; i < _goods.Length; i++)
            {
                var spot = layout.Counter(i);
                var slot = kit.CreateScenery(new Vector2(0.8f, 0.8f), settings.CounterHeight);
                slot.Show(CounterId, VisualStates.Default);
                slot.SetPosition(spot);
                _goods[i] = new GoodsView(kit);
                PortPlacement.Place(_goods[i].Sprite, spot, settings.CounterHeight, OnTop);
            }

            var stash = kit.CreateScenery(new Vector2(1f, 0.8f), settings.CounterHeight);
            stash.Show(StashId, VisualStates.Default);
            stash.SetPosition(layout.Stash);
            _stash = new NumberLabel(kit.CreateLabel(layout.Stash, settings.SmallMachineTextHeight), kit.Texts);
        }

        public void Refresh(ITradeSession session)
        {
            for (var i = 0; i < _goods.Length; i++)
            {
                _goods[i].Show(i < session.Counter.Count ? session.Counter[i] : null);
            }
            var stashed = 0;
            // By menu line, because walking the dictionary through its interface allocates every frame.
            for (var i = 0; i < session.Menu.Count; i++)
            {
                if (session.Stash.TryGetValue(session.Menu[i].ProductKey, out var count))
                {
                    stashed += count;
                }
            }
            _stash.Show("tradeviews.stash", stashed);
        }
    }
}
