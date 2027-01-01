using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Trade
{
    /// <summary>What the port earned, what it wasted and where it lost the most time.</summary>
    public sealed class TradeReportPresenter : ScreenPresenter
    {
        private readonly ITrade _trade;
        private readonly IStorage _storage;
        private readonly IRequestChannel _requests;

        public TradeReportPresenter(
            UiText text, IScreenHost host, ITrade trade, IStorage storage, IRequestChannel requests)
            : base(text, host)
        {
            _trade = trade;
            _storage = storage;
            _requests = requests;
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel
            {
                Title = Text.Get("ui.trade-report.title"),
                Primary = new ActionModel { Text = Text.Get("ui.continue"), Pressed = Host.Close }
            };
            var report = _trade.LastReport;
            if (report == null)
            {
                return model;
            }
            model.Tally = Text.Get("ui.trade-report.wallet", _storage.Tally);
            model.DetailTitle = Text.Get("ui.trade-report.earned", report.Tally);
            AddEarnings(model.Items, report);
            model.LinesTitle = Text.Get("ui.trade-report.lost");
            AddLosses(model.Lines, report);
            if (report.Leftover.Count > 0)
            {
                model.SideTitle = Text.Get("ui.trade-report.leftover");
                AddProducts(model.Side, report.Leftover, ItemMark.None);
            }
            model.DetailBody = report.IsTemporary ? null : RankText(report);
            model.Note = report.Cause.IsEmpty ? null : Text.Get("ui.trade-report.cause", Text.Get(report.Cause));
            AddOxygen(model, report);
            return model;
        }

        // The trader sells oxygen from the report until the shop opens (G86).
        private void AddOxygen(ScreenModel model, TradeReport report)
        {
            var check = _trade.CheckTraderOxygen(out var price);
            if (!report.IsTemporary || check.Reason.Key == "trade.oxygen.none")
            {
                return;
            }
            var purchase = new BuyTraderOxygenRequest { Day = report.Day, OxygenSold = report.OxygenSold };
            model.Secondary = new ActionModel
            {
                Text = Text.Get("ui.trade-report.oxygen", price),
                Pressed = () =>
                {
                    _requests.Send(purchase);
                    Host.Refresh();
                },
                IsEnabled = check.IsOk,
                Reason = check.IsOk ? null : Text.Get(check.Reason),
                IsShortOfTally = check.Reason.Key == "storage.need-tally"
            };
        }

        private void AddEarnings(List<ItemModel> rows, TradeReport report)
        {
            rows.Add(new ItemModel
            {
                Id = "ui.trade-report.orders",
                Title = Text.Get("ui.trade-report.orders", report.OrdersDelivered, report.OrdersTaken)
            });
            AddTally(rows, "ui.trade-report.goods", report.Goods);
            AddTally(rows, "ui.trade-report.tips", report.Tips);
            if (report.IsTemporary)
            {
                return;
            }
            AddTally(rows, "ui.trade-report.services", report.ServicePay);
            Add(rows, "ui.trade-report.reputation",
                Text.Get("ui.trade-report.reputation-change", Signed(report.ReputationChange), report.ReputationAfter));
        }

        private void AddLosses(List<ItemModel> rows, TradeReport report)
        {
            if (report.ShipsLeft > 0)
            {
                Add(rows, "ui.trade-report.ships-left", report.ShipsLeft.ToString());
            }
            AddProducts(rows, report.Lost, ItemMark.Missing);
            if (rows.Count == 0)
            {
                Add(rows, "ui.trade-report.no-loss", null);
            }
        }

        private void AddProducts(List<ItemModel> rows, IReadOnlyList<ItemAmount> products, ItemMark mark)
        {
            foreach (var product in products)
            {
                rows.Add(new ItemModel
                {
                    Id = product.ItemId,
                    IconId = ProductKey.IdOf(product.ItemId),
                    Title = Text.Name(product.ItemId),
                    Value = Text.Get("ui.count", product.Quantity),
                    Mark = mark
                });
            }
        }

        private string RankText(TradeReport report)
        {
            var text = Text.Get("ui.trade-report.rank", report.Rank, report.HighestRank);
            return report.Rank < report.HighestRank ? text + "\n" + Text.Get("ui.trade-report.rank-kept") : text;
        }

        private void AddTally(List<ItemModel> rows, string key, int amount)
        {
            if (amount != 0)
            {
                Add(rows, key, Text.Tally(amount));
            }
        }

        private void Add(List<ItemModel> rows, string key, string value)
        {
            rows.Add(new ItemModel { Id = key, Title = Text.Get(key), Value = value });
        }

        private static string Signed(int amount)
        {
            return amount > 0 ? "+" + amount : amount.ToString();
        }
    }
}
