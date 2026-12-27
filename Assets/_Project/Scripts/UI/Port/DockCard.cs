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
    /// <summary>One dock: the ship, its order and patience, and the service it asks for.</summary>
    public sealed class DockCard : MonoBehaviour
    {
        private static readonly string[] s_patienceSprites = { "Patience_Enough", "Patience_Low", "Patience_Danger" };

        // By ServiceKind; the names are the end of the text keys.
        private static readonly string[] s_kinds = { "recharge", "hull", "diagnosis" };

        private static readonly ColorRole[] s_patienceColors = { ColorRole.Text, ColorRole.Warning, ColorRole.Danger };

        [SerializeField] private UiTheme _theme;
        [SerializeField] private ThemedText _dock;
        [SerializeField] private Image _icon;
        [SerializeField] private ThemedText _product;
        [SerializeField] private UiGauge _patience;
        [SerializeField] private RectTransform _service;
        [SerializeField] private ThemedText _serviceTitle;
        [SerializeField] private ThemedText _servicePay;
        [SerializeField] private ThemedText _serviceStatus;
        [SerializeField] private UiGauge _serviceProgress;

        private Shown<string> _state;
        private Shown<string> _shipType;
        private Shown<string> _productKey;
        private Shown<int> _seconds;
        private Shown<ServiceKind> _serviceKind;
        private Shown<string> _serviceState;
        private Shown<int> _serviceCount;

        public void Forget()
        {
            _state.Forget();
            _shipType.Forget();
            _productKey.Forget();
            _seconds.Forget();
            _serviceKind.Forget();
            _serviceState.Forget();
            _serviceCount.Forget();
        }

        public void Show(ITradeDock dock, UiText text, int servicePay)
        {
            var state = StateOf(dock);
            // Not short-circuited: both values must be remembered.
            if (_state.Changes(state) | _shipType.Changes(dock.Ship?.TypeId))
            {
                var shipName = dock.Ship == null ? null : NameOf(text, dock.Ship.TypeId);
                _dock.Set(state == "ship"
                    ? text.Get("ui.port.dock.ship", dock.Index + 1, shipName)
                    : text.Get("ui.port.dock." + state, dock.Index + 1));
                _dock.SetColor(dock.NeedsReset ? ColorRole.Danger : ColorRole.TextSecondary);
            }
            ShowOrder(dock.Ship?.Order, text);
            ShowService(dock.Ship?.Service, text, servicePay);
            ShowPatience(dock.Ship, text);
        }

        // Before the delivery a service shares the order's clock; only afterwards it has its own.
        private void ShowPatience(ITradeShip ship, UiText text)
        {
            var order = ship?.Order;
            var service = ship?.Service;
            var isServiceWaiting = order == null && service is { Timing: ServiceTiming.AfterDelivery, PatienceMax: > 0f, Patience: > 0f }
                && service.State is ServiceState.Offered or ServiceState.Accepted;
            _patience.SetVisible(order != null || isServiceWaiting);
            if (order != null)
            {
                ShowClock(_patience, order.Patience, order.PatienceMax, text);
            }
            else if (isServiceWaiting)
            {
                ShowClock(_patience, service.Patience, service.PatienceMax, text);
            }
        }

        private void ShowOrder(ITradeOrder order, UiText text)
        {
            if (_productKey.Changes(order?.ProductKey))
            {
                var sprite = order == null ? null : UiIcons.Find(_theme, ProductKey.IdOf(order.ProductKey));
                _icon.sprite = sprite;
                _icon.gameObject.SetActive(sprite != null);
                _product.SetOrHide(order == null ? null : text.Name(order.ProductKey));
                _seconds.Forget();
            }
        }

        private void ShowService(ITradeService service, UiText text, int pay)
        {
            var isShown = service != null && service.State is ServiceState.Offered or ServiceState.Accepted;
            if (_service.gameObject.activeSelf != isShown)
            {
                _service.gameObject.SetActive(isShown);
            }
            if (!isShown)
            {
                return;
            }
            if (_serviceKind.Changes(service.Kind))
            {
                _serviceTitle.Set(text.Get("ui.port.service." + s_kinds[(int)service.Kind]));
                _servicePay.Set(text.Get("ui.port.gain", pay));
            }
            var status = StatusOf(service, out var count);
            // Not short-circuited: both values must be remembered.
            if (_serviceState.Changes(status) | _serviceCount.Changes(count))
            {
                _serviceStatus.Set(text.Get("ui.port.service." + status, count, service.Leaks.Count));
                _serviceStatus.SetColor(service.IsPaused ? ColorRole.Danger : ColorRole.TextSecondary);
            }
            var hasBar = service.State == ServiceState.Accepted && service.Kind == ServiceKind.Hull;
            _serviceProgress.SetVisible(hasBar);
            if (hasBar)
            {
                _serviceProgress.SetRatio(service.Progress);
            }
        }

        private void ShowClock(UiGauge gauge, float left, float max, UiText text)
        {
            var level = (int)PortReader.LevelOf(left, max);
            gauge.SetRatio(max > 0f ? left / max : 0f);
            gauge.SetSkin(s_patienceSprites[level], s_patienceColors[level]);
            if (_seconds.Changes(Mathf.CeilToInt(left)))
            {
                gauge.SetText(text.Get("ui.port.seconds", _seconds.Value));
                gauge.SetTextColor(level == (int)PatienceLevel.Danger ? ColorRole.Danger : ColorRole.Text);
            }
        }

        /// <returns>End of the text key.</returns>
        private static string StatusOf(ITradeService service, out int count)
        {
            count = 0;
            if (service.IsPaused)
            {
                return service.Kind == ServiceKind.Diagnosis ? "wrong" : "missed";
            }
            var isAccepted = service.State == ServiceState.Accepted;
            if (service.Kind != ServiceKind.Hull)
            {
                return isAccepted ? "accepted" : "offered";
            }
            if (!isAccepted)
            {
                return "leaks";
            }
            for (var i = 0; i < service.Leaks.Count; i++)
            {
                count += service.Leaks[i].IsSealed ? 1 : 0;
            }
            return "sealed";
        }

        private static string NameOf(UiText text, string typeId)
        {
            var key = "ui.port.ship." + typeId;
            return text.Get(text.Has(key) ? key : "ui.port.ship.unknown");
        }

        private static string StateOf(ITradeDock dock)
        {
            if (dock.NeedsReset)
            {
                return "jammed";
            }
            return dock.Ship == null ? "empty" : dock.Ship.State switch
            {
                ShipState.Docking => "docking",
                ShipState.Undocking => "undocking",
                _ => "ship"
            };
        }
    }
}
