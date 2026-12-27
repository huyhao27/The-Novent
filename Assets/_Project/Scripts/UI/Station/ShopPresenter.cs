using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class ShopPresenter : ScreenPresenter
    {
        private readonly IShop _shop;
        private readonly IStorage _storage;
        private readonly IRequestChannel _requests;
        private readonly ItemPicker _picker = new();

        public ShopPresenter(UiText text, IScreenHost host, IShop shop, IStorage storage, IRequestChannel requests)
            : base(text, host)
        {
            _shop = shop;
            _storage = storage;
            _requests = requests;
        }

        public override void Reset()
        {
            _picker.Clear();
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel
            {
                Title = Text.Get("ui.shop.title"),
                Tally = Text.Tally(_storage.Tally),
                EmptyText = Text.Get("ui.shop.empty")
            };
            // What the engine needs comes first: it is the reason most visits happen.
            AddRows(model.Items, true);
            AddRows(model.Items, false);
            var selected = _picker.Mark(model.Items);
            if (selected != null)
            {
                Describe(model, Find(selected.Id));
            }
            return model;
        }

        private void AddRows(List<ItemModel> rows, bool isForEngine)
        {
            foreach (var entry in _shop.Offers)
            {
                if (IsForEngine(entry) == isForEngine)
                {
                    rows.Add(Row(entry));
                }
            }
        }

        private ItemModel Row(ShopEntryDef entry)
        {
            var remaining = _shop.Remaining(entry.Id);
            var isGone = remaining == 0;
            return new ItemModel
            {
                Id = entry.Id,
                IconId = entry.ItemId,
                Title = Text.Name(entry.ItemId),
                Subtitle = isGone ? SoldOut(entry)
                    : IsForEngine(entry) ? Text.Get("ui.shop.for-engine")
                    : remaining > 0 ? Text.Get("ui.shop.remaining", remaining) : null,
                Value = Text.Tally(entry.Price),
                Mark = isGone ? ItemMark.Locked : _storage.Tally < entry.Price ? ItemMark.Missing : ItemMark.None,
                IsDimmed = isGone
            };
        }

        private void Describe(ScreenModel model, ShopEntryDef entry)
        {
            var verdict = _shop.CheckBuy(entry.Id);
            var left = _storage.Tally - entry.Price;
            model.DetailIconId = entry.ItemId;
            model.DetailTitle = Text.Name(entry.ItemId);
            model.DetailBody = Text.Get("ui.storage.have", _storage.Count(entry.ItemId));
            model.Lines.Add(new ItemModel { Id = "price", Title = Text.Get("ui.price"), Value = Text.Tally(entry.Price) });
            model.Note = left >= 0 ? Text.Get("ui.shop.after", _storage.Tally, left) : Text.Get("ui.shop.short", -left);
            model.Primary = new ActionModel
            {
                Text = Text.Get("ui.shop.buy"),
                IsEnabled = verdict.IsOk,
                Reason = Text.Reason(verdict),
                IsShortOfTally = !verdict.IsOk && left < 0,
                Pressed = () => Buy(entry)
            };
        }

        private void Buy(ShopEntryDef entry)
        {
            var before = _storage.Tally;
            _requests.Send(new BuyRequest { EntryId = entry.Id });
            // Solo and host only: a guest's purchase is confirmed by the storage that arrives later.
            if (_storage.Tally < before)
            {
                Host.Notify(new TextRef("ui.shop.done", new TextRef("item." + entry.ItemId)));
            }
        }

        private string SoldOut(ShopEntryDef entry)
        {
            return Text.Get(entry.LifetimeLimit > 0 ? "ui.shop.bought" : "ui.shop.sold-out");
        }

        private static bool IsForEngine(ShopEntryDef entry)
        {
            return entry.LifetimeLimit > 0;
        }

        private ShopEntryDef Find(string id)
        {
            foreach (var entry in _shop.Offers)
            {
                if (entry.Id == id)
                {
                    return entry;
                }
            }
            return null;
        }
    }
}
