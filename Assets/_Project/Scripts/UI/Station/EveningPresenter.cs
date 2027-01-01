using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    /// <summary>Tonight: sell, fly out, or go to bed.</summary>
    public sealed class EveningPresenter : ScreenPresenter
    {
        private const string Trade = "trade";
        private const string Night = "night";
        private const string Sleep = "sleep";

        private readonly IDayCycle _day;
        private readonly ITrade _trade;
        private readonly IExpedition _expedition;
        private readonly IStorage _storage;
        private readonly IStation _station;
        private readonly ITradePreparation _preparation;
        private readonly IRequestChannel _requests;
        private readonly ItemPicker _picker = new();

        public EveningPresenter(
            UiText text, IScreenHost host, IDayCycle day, ITrade trade, IExpedition expedition, IStorage storage,
            IStation station, ITradePreparation preparation = null, IRequestChannel requests = null)
            : base(text, host)
        {
            _day = day;
            _trade = trade;
            _expedition = expedition;
            _storage = storage;
            _station = station;
            _preparation = preparation;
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

        public override void Activate(string id)
        {
            if (!CheckOf(id).IsOk)
            {
                return;
            }
            if (id == Sleep && _preparation?.IsCoop == true && _day.Phase == DayPhase.Evening)
            {
                Vote(_day.Day, _preparation.SkipRevision, true);
                return;
            }
            Host.Open(id switch
            {
                Trade => ScreenId.TradeMenu,
                Night => ScreenId.Airlock,
                _ => ScreenId.Sleep
            });
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel
            {
                Title = Text.Get("ui.evening.title"),
                Subtitle = Text.Get("ui.day-phase", _day.Day, Text.Get("daycycle.phase." + _day.Phase)),
                Tally = Text.Tally(_storage.Tally)
            };
            if (_preparation?.IsSkipPending == true && _day.Phase == DayPhase.Evening)
            {
                var revision = _preparation.SkipRevision;
                var day = _day.Day;
                model.DetailBody = Text.Get(_preparation.HasVotedToSkip ? "ui.evening.skip-wait" : "ui.evening.skip-proposal");
                model.Primary = new ActionModel
                {
                    Text = Text.Get("ui.evening.skip-yes"),
                    IsEnabled = !_preparation.HasVotedToSkip,
                    Pressed = () => Vote(day, revision, true)
                };
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.evening.skip-no"),
                    IsEnabled = true,
                    Pressed = () => Vote(day, revision, false)
                };
                return model;
            }
            model.Items.Add(Card(Trade, Text.Get(_trade.NextStage switch
            {
                TradeStage.Tutorial => "ui.evening.trade-tutorial",
                TradeStage.Temporary => "ui.evening.trade-temporary",
                _ => "ui.evening.trade-body"
            })));
            model.Items.Add(Card(Night, Text.Get("ui.evening.night-body")));
            model.Items.Add(Card(Sleep, _preparation?.IsCoop == true ? null : Text.Get("ui.evening.sleep-body", _day.Day + 1)));
            if (_picker.Id == null)
            {
                // The first thing that can be done tonight is also the one the chapter needs.
                _picker.Select(model.Items.Find(card => !card.IsLocked)?.Id);
            }
            _picker.Mark(model.Items);
            // In the evening the port's own spot opens this screen, not the repair.
            if (!_station.IsWorking(GameIds.RoomPort))
            {
                model.Secondary = new ActionModel
                {
                    Text = Text.Get("ui.evening.repair-port"),
                    IsEnabled = true,
                    Pressed = () => Host.Open(ScreenId.RepairPort)
                };
            }

            return model;
        }

        private void Vote(int day, int revision, bool isYes)
        {
            _requests.Send(new VoteSkipEveningRequest { Day = day, Revision = revision, IsYes = isYes });
        }

        private ItemModel Card(string id, string body)
        {
            var verdict = CheckOf(id);
            return new ItemModel
            {
                Id = id,
                IconId = "evening/" + id,
                Title = Text.Get(id == Sleep && _preparation?.IsCoop == true ? "ui.evening.skip-evening" : "ui.evening." + id),
                Subtitle = body,
                Value = Text.Reason(verdict),
                Mark = verdict.IsOk ? ItemMark.None : ItemMark.Locked,
                IsLocked = !verdict.IsOk
            };
        }

        private Verdict CheckOf(string id)
        {
            return id switch
            {
                Trade => _trade.CheckOpen(),
                Night => _expedition.CheckDepart(),
                _ => _day.CheckSleep()
            };
        }
    }
}
