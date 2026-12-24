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
        [SerializeField] private UiItemList _list;

        private readonly List<ITradeMenuItem> _items = new();
        private readonly List<ItemModel> _rows = new();

        protected override void Rebuild(ITradeSession session)
        {
            var hidden = PortReader.CollectMenu(session, Settings.MaxMenuRows, _items);
            _rows.Clear();
            foreach (var item in _items)
            {
                var isLeft = item.Remaining > 0;
                _rows.Add(new ItemModel
                {
                    Id = item.ProductKey,
                    IconId = ProductKey.IdOf(item.ProductKey),
                    Title = Text.Name(item.ProductKey),
                    Value = isLeft ? Text.HaveNeed(item.Remaining, item.Limit) : Text.Get("ui.port.sold-out"),
                    IsDimmed = !isLeft
                });
            }
            if (hidden > 0)
            {
                _rows.Add(new ItemModel { Title = Text.Get("ui.port.more", hidden) });
            }
            _list.Bind(_rows);
        }
    }
}
