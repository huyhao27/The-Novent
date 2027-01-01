using System.Collections.Generic;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Screens
{
    /// <summary>
    /// Draws a ScreenModel with the widgets its prefab has. Every reference is optional: a layout
    /// leaves out what it does not show.
    /// </summary>
    public sealed class ScreenView : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;

        [Header("Header")]
        [SerializeField] private ThemedText _title;
        [SerializeField] private ThemedText _subtitle;
        [SerializeField] private ThemedText _tally;
        [SerializeField] private UiGauge _capacity;
        [SerializeField] private Button _close;

        [Header("Lists")]
        [SerializeField] private UiItemList _tabs;
        [SerializeField] private UiItemList _items;
        [SerializeField] private ThemedText _emptyText;

        [Header("Detail")]
        [SerializeField] private Image _picture;
        [SerializeField] private Image _detailIcon;

        [Tooltip("Two pictures with an arrow, for upgrades that change the look. Stands in for the icon.")]
        [SerializeField] private GameObject _detailPair;
        [SerializeField] private Image _detailBefore;
        [SerializeField] private Image _detailAfter;
        [SerializeField] private ThemedText _detailTitle;
        [SerializeField] private ThemedText _detailBody;
        [SerializeField] private ThemedText _linesTitle;
        [SerializeField] private UiItemList _lines;

        [Header("Side")]
        [SerializeField] private ThemedText _sideTitle;
        [SerializeField] private UiItemList _side;

        [Header("Actions")]
        [SerializeField] private UiStepper _stepper;
        [SerializeField] private UiActionButton _primary;
        [SerializeField] private UiActionButton _secondary;
        [SerializeField] private UiActionButton _extra;
        [SerializeField] private ThemedText _note;

        [SerializeField] private UiTooltip _tooltip;

        private IScreenHost _host;
        private UiItem _explained;
        private ScreenPresenter _presenter;

        /// <summary>The selected list item, else the main button, else the way out.</summary>
        public GameObject DefaultSelection
        {
            get
            {
                var selected = _items != null ? _items.SelectedItem : null;
                if (selected != null)
                {
                    return selected;
                }
                if (_primary != null && _primary.IsUsable)
                {
                    return _primary.gameObject;
                }
                if (_secondary != null && _secondary.IsUsable)
                {
                    return _secondary.gameObject;
                }
                return _close != null && _close.gameObject.activeInHierarchy ? _close.gameObject : null;
            }
        }

        /// <summary>For a picture a panel lays by the second button; null when the screen has none.</summary>
        public RectTransform SecondButton => _secondary != null ? (RectTransform)_secondary.transform : null;

        public void Connect(ScreenPresenter presenter, IScreenHost host)
        {
            _presenter = presenter;
            _host = host;
            if (_close != null)
            {
                _close.onClick.AddListener(host.Close);
                UiSounds.MarkBack(_close);
            }
            Connect(_tabs, _presenter.SelectTab, null);
            Connect(_items, HandleItemClicked, HandleItemFocused);
            if (_items != null)
            {
                _items.Stepped += HandleItemStepped;
            }
            Connect(_side, _presenter.ActivateSide, null);
            Connect(_lines, null, null);
            if (_stepper != null)
            {
                _stepper.Stepped += HandleStepped;
            }
        }

        public void Bind(ScreenModel model)
        {
            Set(_title, model.Title);
            Set(_subtitle, model.Subtitle);
            Set(_tally, model.Tally);
            if (_capacity != null)
            {
                _capacity.SetVisible(model.CapacityText != null);
                _capacity.SetRatio(model.CapacityRatio);
                _capacity.SetText(model.CapacityText);
            }
            if (_close != null)
            {
                _close.gameObject.SetActive(model.CanClose);
            }
            Set(_tabs, model.Tabs);
            Set(_items, model.Items);
            Set(_emptyText, model.Items.Count == 0 ? model.EmptyText : null);

            Set(_picture, model.PictureId);
            var isPair = _detailPair != null && model.DetailNextIconId != null;
            Set(_detailIcon, isPair ? null : model.DetailIconId);
            if (_detailPair != null)
            {
                _detailPair.SetActive(isPair);
                Set(_detailBefore, isPair ? model.DetailIconId : null);
                Set(_detailAfter, isPair ? model.DetailNextIconId : null);
            }
            Set(_detailTitle, model.DetailTitle);
            Set(_detailBody, model.DetailBody);
            Set(_linesTitle, model.LinesTitle);
            Set(_lines, model.Lines);
            Set(_sideTitle, model.SideTitle);
            Set(_side, model.Side);

            if (_stepper != null)
            {
                _stepper.Bind(model.Stepper);
            }
            Set(_primary, model.Primary);
            Set(_secondary, model.Secondary);
            Set(_extra, model.Extra);
            Set(_note, model.Note);
            // A focused item asks for a refresh itself, so its tooltip has to outlive that refresh.
            ShowTooltip(_explained != null && _explained.gameObject.activeInHierarchy ? _explained : null);
        }

        private void Connect(UiItemList list, System.Action<string> clicked, System.Action<string> focused)
        {
            if (list == null)
            {
                return;
            }
            list.Clicked += item =>
            {
                if (clicked != null)
                {
                    clicked(item.Model.Id);
                    _host.Refresh();
                }
            };
            list.Focused += item =>
            {
                ShowTooltip(item);
                focused?.Invoke(item.Model.Id);
            };
            list.Unfocused += () => ShowTooltip(null);
            list.Hovered += (item, isOver) => ShowTooltip(isOver ? item : null);
        }

        private void HandleItemClicked(string id)
        {
            _presenter.Select(id);
            _presenter.Activate(id);
        }

        private void HandleItemFocused(string id)
        {
            _presenter.Select(id);
            _host.Refresh();
        }

        private void HandleItemStepped(UiItem item, int delta)
        {
            _presenter.Select(item.Model.Id);
            HandleStepped(delta);
        }

        private void HandleStepped(int delta)
        {
            _presenter.Step(delta);
            _host.Refresh();
        }

        private void ShowTooltip(UiItem item)
        {
            _explained = item;
            if (_tooltip == null)
            {
                return;
            }
            if (item != null)
            {
                _tooltip.Show(item.Model.Tooltip, (RectTransform)item.transform);
            }
            else
            {
                _tooltip.Hide();
            }
        }

        private void Set(Image image, string id)
        {
            if (image == null)
            {
                return;
            }
            var sprite = UiIcons.Find(_theme, id);
            image.sprite = sprite;
            image.gameObject.SetActive(sprite != null);
        }

        private void Set(UiActionButton button, ActionModel action)
        {
            if (button != null)
            {
                button.Bind(action, _host);
            }
        }

        private static void Set(ThemedText label, string text)
        {
            if (label != null)
            {
                label.SetOrHide(text);
            }
        }

        private static void Set(UiItemList list, List<ItemModel> items)
        {
            if (list != null)
            {
                list.Bind(items);
            }
        }
    }
}
