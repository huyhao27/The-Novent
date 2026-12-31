using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.StationViews;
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
        private readonly IWorldLabel[] _names;
        private readonly string[] _keys;
        private readonly PortKit _kit;
        private readonly IPortLayout _layout;
        private readonly NumberLabel _stash;
        private readonly IWorldLabel _empty;

        public CounterView(PortKit kit, IPortLayout layout)
        {
            _kit = kit;
            _layout = layout;
            var settings = kit.Settings;
            _goods = new GoodsView[layout.CounterSlots];
            _names = new IWorldLabel[_goods.Length];
            _keys = new string[_goods.Length];
            for (var i = 0; i < _goods.Length; i++)
            {
                var spot = layout.Counter(i);
                var slot = kit.CreateScenery(new Vector2(0.8f, 0.8f), settings.CounterHeight);
                slot.Show(CounterId, VisualStates.Default);
                slot.SetPosition(spot);
                _goods[i] = new GoodsView(kit);
                PortPlacement.Place(_goods[i].Sprite, spot, settings.CounterHeight, OnTop);
                _names[i] = kit.CreateLabel(PortPlacement.Beside(spot, 0.58f), settings.CounterHeight,
                    anchor: TextAnchor.MiddleLeft);
                _names[i].SetVisible(false);
            }

            var stash = kit.CreateScenery(new Vector2(1f, 0.8f), settings.CounterHeight);
            stash.Show(StashId, VisualStates.Default);
            stash.SetPosition(layout.Stash);
            _stash = new NumberLabel(kit.CreateLabel(PortPlacement.Beside(layout.Stash, 0.6f), -0.52f,
                anchor: TextAnchor.MiddleLeft), kit.Texts);
            if (_goods.Length > 0)
            {
                var counter = kit.CreateLabel(layout.Counter(0), settings.CounterHeight + 0.8f);
                counter.SetText(kit.Texts.Get("tradeviews.counter"));
                var middle = layout.Counter(_goods.Length / 2);
                _empty = kit.CreateLabel(PortPlacement.Beside(middle, 0.6f), settings.CounterHeight,
                    anchor: TextAnchor.MiddleLeft);
                _empty.SetText(kit.Texts.Get("tradeviews.counter.empty"));
            }
        }

        public void Refresh(ITradeSession session)
        {
            var isEmpty = true;
            for (var i = 0; i < _goods.Length; i++)
            {
                var key = i < session.Counter.Count ? session.Counter[i] : null;
                isEmpty &= key == null;
                if (_keys[i] == key)
                {
                    continue;
                }
                _keys[i] = key;
                _goods[i].Show(key);
                _names[i].SetVisible(key != null);
                if (key != null)
                {
                    _names[i].SetText(_kit.Texts.Get(PortReadings.NameOf(key)));
                }
            }
            _empty?.SetVisible(isEmpty);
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

        public void Draw(ShapeBatch batch)
        {
            for (var i = 0; i < _keys.Length; i++)
            {
                if (_keys[i] != null)
                {
                    var center = IsoView.PushBack(_layout.Counter(i).ToWorld(_kit.Settings.CounterHeight), -OnTop / 2f);
                    batch.AddDisc(center, 0.45f, _kit.Settings.Dim);
                    batch.AddDisc(center, 0.40f, _kit.Settings.MarkBack);
                }
            }
        }
    }
}
