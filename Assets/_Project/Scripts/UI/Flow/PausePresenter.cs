using System;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;

namespace Novent.UI.Flow
{
    /// <summary>Resume, notebook, settings, leave. Leaving says what it costs before it does anything.</summary>
    public sealed class PausePresenter : ScreenPresenter
    {
        private const string Resume = "resume";
        private const string Notebook = "notebook";
        private const string Settings = "settings";
        private const string Abandon = "abandon";
        private const string ToMenu = "to-menu";

        private readonly IExpedition _expedition;
        private readonly ITrade _trade;
        private readonly IGear _gear;
        private readonly IWorldLibrary _worlds;
        private readonly ISceneFlow _flow;
        private readonly IRequestChannel _requests;
        private readonly Func<INetSession> _session;

        public PausePresenter(
            UiText text,
            IScreenHost host,
            IExpedition expedition,
            ITrade trade,
            IGear gear,
            IWorldLibrary worlds,
            ISceneFlow flow,
            IRequestChannel requests,
            Func<INetSession> session)
            : base(text, host)
        {
            _expedition = expedition;
            _trade = trade;
            _gear = gear;
            _worlds = worlds;
            _flow = flow;
            _requests = requests;
            _session = session;
        }

        private bool IsOut => _expedition.Current != null;

        public override ScreenModel Build()
        {
            var model = new ScreenModel
            {
                Title = Text.Get("ui.pause.title"),
                Note = TimeRuns(_expedition, _session()) ? Text.Get("ui.pause.time-runs") : null
            };
            Add(model, Resume);
            Add(model, Notebook);
            Add(model, Settings);
            // Only the host can end the trip for everybody; a guest can still leave the game.
            if (IsOut && _session().IsHost)
            {
                Add(model, Abandon);
            }
            Add(model, ToMenu);
            model.Items[0].IsSelected = true;
            return model;
        }

        internal static bool TimeRuns(IExpedition expedition, INetSession session) =>
            expedition.IsCrewTrip || !INetSession.IsAlone(session);

        public override void Activate(string id)
        {
            switch (id)
            {
                case Resume:
                    Host.Close();
                    break;
                case Notebook:
                    Host.Open(ScreenId.Notebook);
                    break;
                case Settings:
                    Host.Open(ScreenId.Settings);
                    break;
                case Abandon:
                    Ask("ui.pause.abandon-title", "ui.pause.abandon", AbandonTrip);
                    break;
                case ToMenu:
                    Ask("ui.pause.quit-title", "ui.pause.to-menu", Quit);
                    break;
            }
        }

        private void Ask(string titleKey, string acceptKey, Action accepted)
        {
            var loss = LossText();
            Host.Confirm(new ConfirmModel
            {
                Title = Text.Get(titleKey),
                Body = loss ?? Text.Get("ui.pause.saved"),
                AcceptText = Text.Get(acceptKey),
                IsDangerous = loss != null,
                Accepted = accepted
            });
        }

        private string LossText()
        {
            if (_trade.Session != null)
            {
                return Text.Get("ui.pause.lose-trade");
            }
            if (!IsOut)
            {
                return null;
            }
            var cargo = _gear.Cargo;
            var count = 0;
            if (cargo != null)
            {
                count = cargo.Specimens.Count;
                foreach (var item in cargo.Items)
                {
                    count += item.Quantity;
                }
            }
            return Text.Get("ui.pause.lose-trip", Text.Weight(cargo?.UsedGrams ?? 0), count);
        }

        private void AbandonTrip()
        {
            Host.Close();
            _requests.Send(new EndTripRequest { Outcome = TripOutcome.Abandoned });
        }

        private void Quit()
        {
            Host.Close();
            // In the station everything is kept; during a trip or a trading hour the last checkpoint
            // stands, so quitting cannot be used to undo a loss.
            if (!IsOut && _trade.Session == null && _session().IsHost)
            {
                _worlds.SaveCurrent();
            }
            if (!_session().IsHost && ((_expedition.IsCrewTrip && _expedition.IsFlying(_session().LocalPlayer))
                || _expedition.PendingCrewChoice != null || _expedition.LastResult is { IsCrewReport: true, IsAwaitingChoice: true }))
            {
                _requests.Send(new EndTripRequest { Outcome = TripOutcome.Abandoned });
            }
            _flow.GoTo(GameScene.MainMenu);
        }

        private void Add(ScreenModel model, string id)
        {
            model.Items.Add(new ItemModel { Id = id, Title = Text.Get("ui.pause." + id) });
        }
    }
}
