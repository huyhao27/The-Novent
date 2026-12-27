using System;
using Novent.Core;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Hud;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>The diagnosis board: six signals, of which one is odd. The number keys go through the trade feature.</summary>
    public sealed class PortBoardPart : PortPart
    {
        [SerializeField] private RectTransform _board;
        [SerializeField] private ThemedText _clock;
        [SerializeField] private ThemedText _footer;
        [SerializeField] private ModuleButton[] _modules = Array.Empty<ModuleButton>();

        private ITradeBoard _open;
        private Shown<int> _seconds;
        private Shown<bool> _isPaused;

        protected override void OnBegin()
        {
            base.OnBegin();
            Services.TryGet(out _open);
            _seconds.Forget();
            _isPaused.Forget();
            SetActive(_board, false);
            foreach (var module in _modules)
            {
                module.Picked += HandlePicked;
            }
        }

        protected override void OnEnd()
        {
            foreach (var module in _modules)
            {
                module.Picked -= HandlePicked;
            }
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            var ship = _open is { IsOpen: true } ? session.Docks[_open.Dock].Ship : null;
            var service = ship?.Service;
            var isShown = service is { Kind: ServiceKind.Diagnosis, State: ServiceState.Accepted };
            SetActive(_board, isShown);
            if (!isShown)
            {
                return;
            }
            // Before the delivery the ship leaves with its order's patience, afterwards with the service's own.
            if (_seconds.Changes(Mathf.Max(0, Mathf.CeilToInt(ship.Order?.Patience ?? service.Patience))))
            {
                _clock.Set(Text.Get("ui.port.seconds", _seconds.Value));
            }
            if (_isPaused.Changes(service.IsPaused))
            {
                _footer.Set(Text.Get(service.IsPaused ? "ui.port.board.wrong" : "ui.port.board.keys"));
                _footer.SetColor(service.IsPaused ? ColorRole.Danger : ColorRole.TextSecondary);
            }
            var comfort = ViewComfort.Current;
            var isSteady = comfort.IsMotionReduced || comfort.IsFlickerReduced;
            for (var i = 0; i < _modules.Length; i++)
            {
                var isFaulty = service.FaultyModule == i + 1;
                _modules[i].Show(isFaulty, SignalPattern.IsLit(i, session.Time, isFaulty, isSteady),
                    service.IsPaused && service.WrongModule == i + 1);
            }
        }

        private void HandlePicked(int module)
        {
            _open?.Pick(module);
        }
    }
}
