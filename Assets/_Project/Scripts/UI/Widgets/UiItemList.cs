using System;
using System.Collections.Generic;
using Novent.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>
    /// A list, grid or tab bar of UiItems. Items are created once and reused by position, so a
    /// refresh keeps the keyboard focus and creates nothing.
    /// </summary>
    public sealed class UiItemList : MonoBehaviour
    {
        [SerializeField] private UiItem _prefab;
        [SerializeField] private RectTransform _content;

        [Tooltip("Optional: keeps the focused item in view.")]
        [SerializeField] private ScrollRect _scroll;

        private readonly List<UiItem> _items = new();
        private int _count;

        public event Action<UiItem> Clicked;

        public event Action<UiItem> Focused;

        public event Action Unfocused;

        public event Action<UiItem, bool> Hovered;

        public event Action<UiItem, int> Stepped;

        /// <summary>Null when no item is selected, or the selected one cannot take focus.</summary>
        public GameObject SelectedItem
        {
            get
            {
                for (var i = 0; i < _count; i++)
                {
                    if (_items[i].Model.IsSelected && _items[i].CanFocus)
                    {
                        return _items[i].gameObject;
                    }
                }
                return null;
            }
        }

        public void Bind(IReadOnlyList<ItemModel> models)
        {
            _count = models?.Count ?? 0;
            for (var i = 0; i < _count; i++)
            {
                if (i == _items.Count)
                {
                    _items.Add(Create());
                }
                _items[i].gameObject.SetActive(true);
                _items[i].Bind(models[i]);
            }
            for (var i = _count; i < _items.Count; i++)
            {
                _items[i].gameObject.SetActive(false);
            }
        }

        private UiItem Create()
        {
            var item = Instantiate(_prefab, _content);
            UiSounds.Attach(item.gameObject);
            item.Clicked += clicked => Clicked?.Invoke(clicked);
            item.Focused += HandleFocused;
            item.Unfocused += () => Unfocused?.Invoke();
            item.Stepped += (stepped, delta) => Stepped?.Invoke(stepped, delta);
            item.Hovered += (hovered, isOver) => Hovered?.Invoke(hovered, isOver);
            return item;
        }

        private void HandleFocused(UiItem item)
        {
            if (_scroll != null)
            {
                ScrollTo((RectTransform)item.transform);
            }
            Focused?.Invoke(item);
        }

        private void ScrollTo(RectTransform item)
        {
            var viewport = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, item);
            var view = viewport.rect;
            var position = _content.anchoredPosition;
            if (bounds.max.y > view.yMax)
            {
                position.y -= bounds.max.y - view.yMax;
            }
            else if (bounds.min.y < view.yMin)
            {
                position.y += view.yMin - bounds.min.y;
            }
            _content.anchoredPosition = position;
        }
    }
}
