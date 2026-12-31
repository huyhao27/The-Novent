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
        [SerializeField] private RectTransform _orderPanel;
        [SerializeField] private ThemedText _dock;
        [SerializeField] private Image _icon;
        [SerializeField] private ThemedText _product;
        [SerializeField] private UiGauge _patience;
        [SerializeField] private RectTransform _service;
        [SerializeField] private ThemedText _serviceTitle;
        [SerializeField] private ThemedText _servicePay;
        [SerializeField] private ThemedText _serviceStatus;
        [SerializeField] private UiGauge _servicePatience;
        [SerializeField] private UiGauge _serviceProgress;

        private Shown<string> _shipType;
        private Shown<string> _productKey;
        private Shown<ServiceKind> _serviceKind;
        private Shown<string> _serviceState;
        private Shown<int> _serviceCount;
        private RectTransform _rect;

        public void Forget()
        {
            _shipType.Forget();
            _productKey.Forget();
            _serviceKind.Forget();
            _serviceState.Forget();
            _serviceCount.Forget();
            _patience.SetText(null);
            if (_servicePatience != null)
            {
                _servicePatience.SetText(null);
            }
        }

        public void PlaceIn(RectTransform area)
        {
            _rect = (RectTransform)transform;
            _rect.SetParent(area, false);
            _rect.anchorMin = _rect.anchorMax = area.pivot;
            _rect.pivot = new Vector2(0f, 1f);
            _rect.sizeDelta = new Vector2(300f, 144f);
            // Each skin contains four marks. Repeat it at the width of the desktop card.
            _patience.RepeatFill(4);
            if (_servicePatience != null)
            {
                _servicePatience.RepeatFill(4);
            }
            if (!TryGetComponent(out ContentSizeFitter fitter))
            {
                fitter = gameObject.AddComponent<ContentSizeFitter>();
            }
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var icon = _icon.GetComponent<LayoutElement>();
            if (icon != null)
            {
                icon.minWidth = icon.preferredWidth = icon.minHeight = icon.preferredHeight = 68f;
            }
        }

        public void Place(Rect area, Vector2 point, int dock)
        {
            _rect.anchoredPosition = PortReader.DockCardPosition(area, point, _rect.rect.size, dock);
        }

        public void Show(ITradeDock dock, UiText text, int servicePay)
        {
            var ship = dock.Ship;
            if (_shipType.Changes(ship.TypeId))
            {
                _dock.Set(text.Get("ui.port.dock", dock.Index + 1, text.Get(PortReader.ShipNameKey(ship.TypeId))));
                _dock.SetColor(ColorRole.TextSecondary);
            }
            ShowOrder(ship?.Order, text);
            ShowService(ship?.Service, text, servicePay);
            var orderPatience = TradeCardReadings.OrderPatience(ship?.Order);
            var servicePatience = TradeCardReadings.ServicePatience(ship);
            // Older HUD prefabs have a single bar that can show either phase.
            if (_servicePatience == null)
            {
                ShowPatience(_patience, orderPatience ?? servicePatience);
                return;
            }
            ShowPatience(_patience, orderPatience);
            ShowPatience(_servicePatience, servicePatience);
        }

        private void ShowOrder(ITradeOrder order, UiText text)
        {
            if (_productKey.Changes(order?.ProductKey))
            {
                var sprite = order == null ? null : UiIcons.Find(_theme, ProductKey.IdOf(order.ProductKey));
                _icon.sprite = sprite;
                _icon.gameObject.SetActive(sprite != null);
                _product.SetOrHide(order == null ? null : text.Name(order.ProductKey));
                var panel = _orderPanel != null ? _orderPanel : _icon.transform.parent;
                panel.gameObject.SetActive(order != null);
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

        private static void ShowPatience(UiGauge gauge, float? ratio)
        {
            gauge.SetVisible(ratio.HasValue);
            if (ratio.HasValue)
            {
                var level = (int)PortReader.LevelOf(ratio.Value, 1f);
                gauge.SetRatio(PortReader.SegmentedPatience(ratio.Value));
                gauge.SetSkin(s_patienceSprites[level], s_patienceColors[level]);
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
    }
}
