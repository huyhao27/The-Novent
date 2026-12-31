using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;
using Novent.UI.Trade;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>What can still be sold.</summary>
    public sealed class PortMenuPart : PortPart
    {
        private const int DesktopRows = 4;

        [SerializeField] private UiItemList _list;

        private readonly List<ITradeMenuItem> _items = new();
        private readonly List<ItemModel> _rows = new();

        protected override void OnBegin()
        {
            base.OnBegin();
            SetActive(_list.transform.parent.Find("Title"), false);
        }

        protected override void Rebuild(ITradeSession session)
        {
            var hidden = PortReader.CollectMenu(session, Mathf.Min(DesktopRows, Settings.MaxMenuRows), _items);
            _rows.Clear();
            foreach (var item in _items)
            {
                _rows.Add(RowFor(item, Text));
            }
            if (hidden > 0)
            {
                _rows.Add(new ItemModel { Title = Text.Get("ui.port.more", hidden) });
            }
            _list.Bind(_rows);
        }

        public static ItemModel RowFor(ITradeMenuItem item, UiText text)
        {
            var isLeft = item.Remaining > 0;
            return new ItemModel
            {
                Id = item.ProductKey,
                IconId = ProductKey.IdOf(item.ProductKey),
                Title = text.Name(item.ProductKey),
                Subtitle = isLeft ? null : text.Get("ui.port.sold-out"),
                Value = text.HaveNeed(Mathf.Max(0, item.Remaining), item.Limit),
                IsDimmed = !isLeft
            };
        }
    }
}
