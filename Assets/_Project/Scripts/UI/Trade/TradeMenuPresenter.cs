using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Trade
{
    /// <summary>What to sell tonight: products on the left, the menu in the middle, what gets loaded on the right.</summary>
    public sealed class TradeMenuPresenter : ScreenPresenter
    {
        private readonly ITrade _trade;
        private readonly IStorage _storage;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly ITradePreparation _preparation;
        private readonly IDayCycle _day;
        private readonly List<MenuLine> _menu = new();
        private readonly ItemPicker _picker = new();
        private int _shownRevision;

        public TradeMenuPresenter(
            UiText text, IScreenHost host, ITrade trade, IStorage storage, IContentDatabase content, IRequestChannel requests,
            ITradePreparation preparation = null, IDayCycle day = null)
            : base(text, host)
        {
            _trade = trade;
            _storage = storage;
            _content = content;
            _requests = requests;
            _preparation = preparation;
            _day = day;
        }

        private bool IsCoop => _preparation?.IsCoop == true;

        private bool IsTutorial => _trade.NextStage == TradeStage.Tutorial;

        private bool IsTemporary => _trade.NextStage == TradeStage.Temporary;

        private int TemporaryMaxOrders => (int)_content.Number("TempPort", "c1", "MaxOrders");

        private int MaxTypes => (int)_content.Number("Menu", "c1", "MaxProductTypes");

        public override void Reset()
        {
            _menu.Clear();
            _picker.Clear();
            if (IsCoop)
            {
                ReadDraft();
                return;
            }
            if (IsTutorial)
            {
                _menu.Add(new MenuLine { ProductKey = TutorialProduct(), Quantity = 1 });
            }
            else if (IsTemporary && _trade.SuggestedPortions > 0)
            {
                _menu.Add(new MenuLine { ProductKey = TutorialProduct(), Quantity = _trade.SuggestedPortions });
            }
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        /// <summary>Puts a product on the menu, unless it is there or the menu has no room for its kind.</summary>
        public override void Activate(string id)
        {
            if (!IsTutorial && !IsOutOfOrder(id) && IndexOf(id) < 0 && HasRoomFor(id))
            {
                _menu.Add(new MenuLine { ProductKey = id, Quantity = 1 });
                SendDraft();
            }
        }

        public override void ActivateSide(string id)
        {
            if (IndexOf(id) >= 0)
            {
                _picker.Select(id);
            }
        }

        public override void Step(int delta)
        {
            var index = IndexOf(_picker.Id);
            if (index < 0 || IsTutorial)
            {
                return;
            }
            var line = _menu[index];
            var max = IsTemporary ? Math.Min(TemporaryMaxOrders, MaxOf(line.ProductKey)) : MaxOf(line.ProductKey);
            line.Quantity = Math.Clamp(line.Quantity + delta, 1, Math.Max(1, max));
            _menu[index] = line;
            SendDraft();
        }

        public override ScreenModel Build()
        {
            if (IsCoop)
            {
                ReadDraft();
            }
            var plan = _trade.PlanMenu(_menu);
            var model = new ScreenModel
            {
                Title = Text.Get("ui.trade-menu.title"),
                Subtitle = Text.Get("ui.trade-menu.length", Text.Number(_trade.NextDuration)),
                Tally = Text.Tally(_storage.Tally),
                EmptyText = Text.Get(IsTutorial ? "ui.trade-menu.tutorial" : "ui.trade-menu.nothing"),
                SideTitle = Text.Get("ui.trade-menu.menu", CountTypes(), MaxTypes)
            };
            AddOffers(model.Items);
            _picker.Mark(model.Items);
            AddMenu(model.Side);
            AddLoad(model, plan);
            AddLineActions(model);
            AddOpen(model, plan);
            return model;
        }

        private void AddOffers(List<ItemModel> items)
        {
            if (IsTutorial)
            {
                return;
            }
            foreach (var offer in _trade.Offers(_menu))
            {
                var isListed = IndexOf(offer.ProductKey) >= 0;
                var isOutOfOrder = IsOutOfOrder(offer.ProductKey);
                var isBlocked = isOutOfOrder || (!isListed && !HasRoomFor(offer.ProductKey));
                items.Add(new ItemModel
                {
                    Id = offer.ProductKey,
                    IconId = offer.ProductId,
                    Title = Text.Get(offer.Name),
                    Subtitle = Text.Get("ui.trade-menu.max", offer.Max),
                    Value = Text.Tally(offer.Price),
                    Stars = offer.Star > 0 ? offer.Star : -1,
                    Mark = isListed ? ItemMark.Enough : ItemMark.None,
                    IsLocked = isBlocked,
                    Tooltip = isOutOfOrder ? Text.Get("ui.trade-menu.port-locked")
                        : isBlocked ? Text.Get("ui.trade-menu.full") : null
                });
            }
        }

        private void AddMenu(List<ItemModel> slots)
        {
            foreach (var line in _menu)
            {
                slots.Add(new ItemModel
                {
                    Id = line.ProductKey,
                    IconId = ProductKey.IdOf(line.ProductKey),
                    Title = Text.Name(line.ProductKey),
                    Value = Text.Get("ui.count", line.Quantity),
                    IsSelected = line.ProductKey == _picker.Id
                });
            }
            for (var i = _menu.Count; i < MaxTypes; i++)
            {
                slots.Add(new ItemModel { Title = Text.Get("ui.trade-menu.slot-empty"), IsEmpty = true });
            }
        }

        private void AddLoad(ScreenModel model, MenuPlan plan)
        {
            model.LinesTitle = Text.Get("ui.trade-menu.load");
            var made = 0;
            foreach (var line in _menu)
            {
                made += line.Quantity;
            }
            var stocked = 0;
            foreach (var product in plan.FromStock)
            {
                stocked += product.Quantity;
            }
            foreach (var material in plan.Materials)
            {
                model.Lines.Add(Line(material.ItemId, material.ItemId, material.Quantity, ItemMark.None));
            }
            AddSpecimens(model.Lines, plan.SpecimenIds);
            foreach (var missing in plan.Missing)
            {
                var line = Line(missing.ItemId, ProductKey.IdOf(missing.ItemId), missing.Quantity, ItemMark.Missing);
                line.Value = Text.Get("ui.trade-menu.short", missing.Quantity);
                model.Lines.Add(line);
            }
            var details = new List<string>();
            if (plan.Verdict.IsOk && made > stocked)
            {
                details.Add(Text.Get("ui.trade-menu.new", made - stocked));
            }
            if (stocked > 0)
            {
                details.Add(Text.Get("ui.trade-menu.stocked", stocked));
            }
            if (_menu.Count > 0)
            {
                details.Add(Text.Get("ui.trade-menu.income", MaxIncome()));
            }
            model.DetailBody = string.Join("\n", details);
            model.Note = Text.Get(IsTutorial ? "ui.trade-menu.tutorial"
                : IsTemporary ? "ui.trade-menu.port-broken" : "ui.trade-menu.loss-warning");
        }

        // Specimens of one species and quality read as one line; the crew does not know them by id.
        private void AddSpecimens(List<ItemModel> lines, IReadOnlyList<string> specimenIds)
        {
            var counts = new Dictionary<string, int>();
            var samples = new List<Specimen>();
            foreach (var specimen in _storage.Specimens)
            {
                if (!Contains(specimenIds, specimen.Id))
                {
                    continue;
                }
                var key = KindOf(specimen);
                if (!counts.TryGetValue(key, out var count))
                {
                    samples.Add(specimen);
                }
                counts[key] = count + 1;
            }
            foreach (var specimen in samples)
            {
                var line = Line(null, SpecimenIcon.Of(specimen), counts[KindOf(specimen)], ItemMark.None);
                line.Id = KindOf(specimen);
                line.Title = Text.Name(specimen);
                line.Stars = specimen.IsLive ? specimen.Stars : -1;
                lines.Add(line);
            }
        }

        private void AddLineActions(ScreenModel model)
        {
            var index = IndexOf(_picker.Id);
            if (index < 0 || IsTutorial)
            {
                return;
            }
            var line = _menu[index];
            var max = MaxOf(line.ProductKey);
            model.Stepper = new StepperModel
            {
                Label = Text.Name(line.ProductKey),
                Value = Text.Get("ui.count", line.Quantity),
                CanDecrease = line.Quantity > 1,
                CanIncrease = line.Quantity < max
            };
            model.Secondary = new ActionModel
            {
                Text = Text.Get("ui.trade-menu.all", max),
                IsEnabled = line.Quantity < max,
                Pressed = () => Step(max - line.Quantity)
            };
            model.Extra = new ActionModel
            {
                Text = Text.Get("ui.trade-menu.remove"), Pressed = () => Remove(line.ProductKey)
            };
        }

        private void AddOpen(ScreenModel model, MenuPlan plan)
        {
            var open = _trade.CheckOpen();
            var verdict = open.IsOk ? plan.Verdict : open;
            if (IsCoop)
            {
                var revision = _preparation.MenuRevision;
                var isReady = !_preparation.IsReady;
                model.Primary = new ActionModel
                {
                    Text = Text.Get(isReady ? "ui.trade-menu.ready" : "ui.trade-menu.cancel-ready"),
                    IsEnabled = _preparation.Draft != null && !_preparation.IsSkipPending && (!isReady || verdict.IsOk),
                    Reason = Text.Reason(verdict),
                    Pressed = () => _requests.Send(new ReadyTradeRequest { Day = _day.Day, Revision = revision, IsReady = isReady })
                };
                model.Subtitle += "\n" + Text.Get("ui.trade-menu.ready-count", _preparation.ReadyCount, _preparation.CrewCount);
                return;
            }
            model.Primary = new ActionModel
            {
                Text = Text.Get("ui.trade-menu.open"),
                IsEnabled = verdict.IsOk,
                Reason = Text.Reason(verdict),
                Pressed = () => Host.Confirm(new ConfirmModel
                {
                    Title = Text.Get("ui.trade-menu.open-title"),
                    Body = Text.Get("ui.trade-menu.open-body"),
                    AcceptText = Text.Get("ui.trade-menu.open"),
                    Accepted = () => _requests.Send(new OpenTradeRequest { Menu = _menu.ToArray() })
                })
            };
        }

        private void Remove(string key)
        {
            var index = IndexOf(key);
            if (index >= 0)
            {
                _menu.RemoveAt(index);
                SendDraft();
            }
        }

        private void ReadDraft()
        {
            _menu.Clear();
            if (_preparation.Draft != null)
            {
                _menu.AddRange(_preparation.Draft);
            }
            _shownRevision = _preparation.MenuRevision;
        }

        private void SendDraft()
        {
            if (IsCoop)
            {
                _requests.Send(new EditTradeMenuRequest { Day = _day.Day, Revision = _shownRevision, Menu = _menu.ToArray() });
                Host.Refresh();
            }
        }

        private ItemModel Line(string id, string iconId, int quantity, ItemMark mark)
        {
            return new ItemModel
            {
                Id = id, IconId = iconId, Title = Text.Name(id), Value = Text.Get("ui.count", quantity), Mark = mark
            };
        }

        private int MaxIncome()
        {
            var income = 0;
            foreach (var line in _menu)
            {
                income += ProductKey.PriceOf(_content, line.ProductKey) * line.Quantity;
            }
            return income;
        }

        private int MaxOf(string key)
        {
            foreach (var offer in _trade.Offers(_menu))
            {
                if (offer.ProductKey == key)
                {
                    return offer.Max;
                }
            }
            return 0;
        }

        private int CountTypes()
        {
            var types = new HashSet<string>();
            foreach (var line in _menu)
            {
                types.Add(ProductKey.IdOf(line.ProductKey));
            }
            return types.Count;
        }

        // The limit counts kinds of product: another quality of a listed species still fits.
        private bool HasRoomFor(string key)
        {
            var productId = ProductKey.IdOf(key);
            return CountTypes() < MaxTypes || _menu.Exists(line => ProductKey.IdOf(line.ProductKey) == productId);
        }

        private int IndexOf(string key)
        {
            return _menu.FindIndex(line => line.ProductKey == key);
        }

        // Only the hull patch sells while the port is broken (G81).
        private bool IsOutOfOrder(string productKey) => IsTemporary && productKey != TutorialProduct();

        private string TutorialProduct()
        {
            foreach (var row in _content.Rows("GameRule"))
            {
                if (row.Id == "TutorialProductID")
                {
                    return row.Text("Value");
                }
            }
            throw new InvalidOperationException("GameRule.csv has no TutorialProductID.");
        }

        private static string KindOf(in Specimen specimen)
        {
            return specimen.SpeciesId + ":" + (specimen.IsLive ? specimen.Stars : 0);
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
