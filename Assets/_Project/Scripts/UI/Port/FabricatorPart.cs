using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Trade;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Port
{
    /// <summary>The machine: state, job, heat, waste, what it makes next, and what is ready.</summary>
    public sealed class FabricatorPart : PortPart
    {
        [SerializeField] private ThemedText _state;
        [SerializeField] private UiGauge _job;
        [SerializeField] private UiGauge _heat;
        [SerializeField] private UiGauge _waste;
        [SerializeField] private UiItemList _queue;
        [SerializeField] private UiItemList _counter;
        [SerializeField] private ThemedText _stash;

        [SerializeField] private RectTransform _dialArea;
        [SerializeField] private UiGauge _dial;
        [SerializeField] private Image _dialProduct;
        [SerializeField] private UiTheme _dialTheme;
        [SerializeField] private RectTransform _blockedBadge;

        [Tooltip("Icons of the queue; the rest is counted.")]
        [SerializeField, Min(1)] private int _maxQueue = 4;

        private readonly List<string> _keys = new();
        private readonly List<ItemModel> _models = new();
        private Shown<MachineState> _shownState;
        private Shown<string> _shownDialProduct;
        private Shown<int> _shownHeat;
        private Shown<int> _shownWaste;
        private float _wasteWarning;

        protected override void OnBegin()
        {
            base.OnBegin();
            _wasteWarning = Services.Get<IContentDatabase>().Number("Waste", "c1", "WarningThreshold");
            _shownState.Forget();
            _shownDialProduct.Forget();
            _shownHeat.Forget();
            _shownWaste.Forget();
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            var state = PortReader.StateOf(session);
            if (_shownState.Changes(state))
            {
                _state.Set(Text.Get("ui.port.machine." + state));
                _state.SetColor(state >= MachineState.CounterFull ? ColorRole.Danger
                    : state == MachineState.Hot ? ColorRole.Warning : ColorRole.Text);
            }
            _job.SetVisible(session.JobProductKey != null);
            _job.SetRatio(session.JobProgress);
            ShowDial(session);
            _heat.SetVisible(session.HasMaintenance);
            _waste.SetVisible(session.HasMaintenance);
            if (session.HasMaintenance)
            {
                Show(_heat, ref _shownHeat, session.Heat, session.MaxHeat, session.IsOverheated, session.Heat >= session.HeatWarning);
                Show(_waste, ref _shownWaste, session.Waste, session.WasteCapacity,
                    (session.Block & TradeBlock.WasteFull) != 0, session.Waste >= session.WasteCapacity * _wasteWarning);
            }
        }

        private void ShowDial(ITradeSession session)
        {
            if (_dialArea == null || Trade.Layout == null
                || !ScreenAnchor.TryProject(_dialArea, Trade.Layout.Fabricator, 1.2f, out var point))
            {
                SetActive(_dial, false);
                SetActive(_blockedBadge, false);
                return;
            }
            var (hasJob, isBlocked) = PortReader.FabricatorDial(session);
            SetActive(_dial, hasJob);
            SetActive(_blockedBadge, isBlocked);
            if (isBlocked && _blockedBadge != null)
            {
                _blockedBadge.localPosition = point + Vector2.up * 62f;
            }
            if (!hasJob || _dial == null)
            {
                return;
            }
            _dial.transform.localPosition = point;
            _dial.SetRatio(session.JobProgress);
            _dial.SetSkin(isBlocked ? "MachineDial_Ring_Bad" : "MachineDial_Ring_Good",
                isBlocked ? ColorRole.Danger : ColorRole.Text);
            if (_dialProduct != null && _shownDialProduct.Changes(session.JobProductKey))
            {
                _dialProduct.sprite = UiIcons.Find(_dialTheme, ProductKey.IdOf(session.JobProductKey));
                SetActive(_dialProduct, _dialProduct.sprite != null);
            }
        }

        protected override void Rebuild(ITradeSession session)
        {
            PortReader.CollectQueue(session, Hands(session), _keys);
            _models.Clear();
            for (var i = 0; i < _keys.Count && i < _maxQueue; i++)
            {
                var isLast = i == _maxQueue - 1 && _keys.Count > _maxQueue;
                _models.Add(new ItemModel
                {
                    Id = _keys[i],
                    IconId = ProductKey.IdOf(_keys[i]),
                    Value = isLast ? Text.Get("ui.port.queue-more", _keys.Count - _maxQueue) : null
                });
            }
            _queue.Bind(_models);

            _models.Clear();
            foreach (var key in session.Counter)
            {
                _models.Add(new ItemModel { Id = key, IconId = key == null ? null : ProductKey.IdOf(key), IsEmpty = key == null });
            }
            _counter.Bind(_models);

            var stashed = 0;
            foreach (var pair in session.Stash)
            {
                stashed += pair.Value;
            }
            _stash.Set(Text.Get("ui.port.stash", stashed));
        }

        private void Show(UiGauge gauge, ref Shown<int> shown, float value, float max, bool isBlocked, bool isWarning)
        {
            var ratio = max > 0f ? value / max : 0f;
            gauge.SetRatio(ratio);
            var color = isBlocked ? ColorRole.Danger : isWarning ? ColorRole.Warning : ColorRole.Text;
            gauge.SetSkin(null, color);
            gauge.SetTextColor(color);
            if (shown.Changes(Mathf.RoundToInt(value)))
            {
                gauge.SetText(Text.HaveNeed(Mathf.RoundToInt(value), Mathf.RoundToInt(max)));
            }
        }
    }
}
