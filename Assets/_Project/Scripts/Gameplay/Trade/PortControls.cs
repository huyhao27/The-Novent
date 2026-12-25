using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>
    /// Puts the local walker in the port and turns what the player presses or holds into requests.
    /// Per machine; changes nothing shared itself.
    /// </summary>
    public sealed class PortControls : ITradePresence, IInteractionProvider
    {
        private const int Priority = InteractionPriority.Cache;

        // Ready-made target ids, so no string is built while collecting.
        private static readonly string[] s_indexIds = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        private readonly TradeService _trade;
        private readonly IWalker _walker;
        private readonly IInteractions _interactions;
        private readonly IPlayerCommands _commands;
        private readonly IRequestChannel _requests;
        private readonly TradeSettings _settings;
        private readonly TradeBalance _balance;
        private readonly Dictionary<string, TextRef> _labels = new();
        private bool _isWorking;
        private TradeWork _work;
        private int _workDock;

        public PortControls(TradeService trade, IWalker walker, IInteractions interactions,
            IPlayerCommands commands, IRequestChannel requests, TradeSettings settings, TradeBalance balance)
        {
            _trade = trade;
            _walker = walker;
            _interactions = interactions;
            _commands = commands;
            _requests = requests;
            _settings = settings;
            _balance = balance;
        }

        public void Enter()
        {
            _walker.Enter(_trade.Port.Geometry, _settings.Start, _settings.StartFacing, WalkPace.Port);
            // The key still held from the menu must not count as the first press.
            _interactions.Cancel();
            _interactions.SetActor(_walker);
            _interactions.AddProvider(this);
        }

        public void Leave()
        {
            _isWorking = false;
            _interactions.RemoveProvider(this);
            _interactions.Cancel();
            _interactions.SetActor(null);
            _walker.Leave();
        }

        public void Step()
        {
            SyncWork();
            _walker.IsCarrying = _trade.Session?.Hand(_walker.Owner) != null;
            if (!_commands.Current.DeclinePressed)
            {
                return;
            }
            var spot = _trade.Port.Nearest(_walker.Position);
            if (spot.Kind == PortSpotKind.Dock)
            {
                _requests.Send(new DeclineServiceRequest { Dock = spot.Index });
            }
        }

        public bool IsInReach(PlayerId sender, PortSpotKind kind, int index)
        {
            return sender != _walker.Owner || _trade.Port.IsInReach(_walker.Position, kind, index);
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            var session = (TradeSession)_trade.Session;
            if (session == null)
            {
                return;
            }
            var spot = _trade.Port.Nearest(actor.Position);
            var kind = session.ActionAt(actor.Owner, spot);
            if (kind == null)
            {
                return;
            }
            options.Add(new InteractionOption(kind, TargetId(spot.Index), spot.Position, Priority,
                HoldSeconds(kind), InteractionButton.Interact, InteractionInterrupts.None, null,
                Label(session, kind, spot)));
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            var session = (TradeSession)_trade.Session;
            if (session == null)
            {
                return false;
            }
            var spot = _trade.Port.Nearest(actor.Position);
            return spot.Position == option.Position && session.ActionAt(actor.Owner, spot) == option.Kind;
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            var index = option.TargetId[0] - '0';
            switch (option.Kind)
            {
                case TradeInteractionKinds.Take:
                    _requests.Send(new TakeProductRequest { CounterSlot = index });
                    break;
                case TradeInteractionKinds.Put:
                    _requests.Send(new PutProductRequest { CounterSlot = index });
                    break;
                case TradeInteractionKinds.Stash:
                    _requests.Send(new StashProductRequest());
                    break;
                case TradeInteractionKinds.Deliver:
                    _requests.Send(new DeliverProductRequest { Dock = index });
                    break;
                case TradeInteractionKinds.Accept:
                    _requests.Send(new AcceptServiceRequest { Dock = index });
                    break;
                case TradeInteractionKinds.Dispose:
                    _requests.Send(new DisposeWasteRequest());
                    break;
                case TradeInteractionKinds.Reset:
                    _requests.Send(new ResetDockRequest { Dock = index });
                    break;
            }
        }

        // Cooling and services keep their progress, so the rules need to know while the key is down.
        private void SyncWork()
        {
            var hold = _interactions.Hold;
            var kind = hold.HasValue ? hold.Value.Option.Kind : null;
            var isWorking = kind == TradeInteractionKinds.Cool || kind == TradeInteractionKinds.Service;
            var work = kind == TradeInteractionKinds.Service ? TradeWork.Service : TradeWork.Cooling;
            var dock = isWorking && work == TradeWork.Service ? hold.Value.Option.TargetId[0] - '0' : 0;
            if (isWorking == _isWorking && (!isWorking || (work == _work && dock == _workDock)))
            {
                return;
            }
            _isWorking = isWorking;
            _work = isWorking ? work : _work;
            _workDock = isWorking ? dock : _workDock;
            _requests.Send(new SetTradeWorkRequest { Work = _work, Dock = _workDock, IsActive = isWorking });
        }

        // Kept-progress holds ask for the whole job; the option disappears as soon as the rules finish it.
        private float HoldSeconds(string kind)
        {
            switch (kind)
            {
                case TradeInteractionKinds.Dispose:
                    return (float)_balance.DisposalDuration;
                case TradeInteractionKinds.Reset:
                    return (float)_balance.ResetDuration;
                case TradeInteractionKinds.Cool:
                    return (float)(_balance.MaxHeat / _balance.ManualCooling) + _settings.HoldMargin;
                case TradeInteractionKinds.Service:
                    return (float)_balance.ServiceDuration + _settings.HoldMargin;
                default:
                    return 0f;
            }
        }

        private TextRef Label(TradeSession session, string kind, PortSpot spot)
        {
            var isTake = kind == TradeInteractionKinds.Take;
            var cacheKey = isTake ? session.Counter[spot.Index] : kind;
            if (!_labels.TryGetValue(cacheKey, out var label))
            {
                label = isTake
                    ? new TextRef("prompt." + kind, _trade.ProductName(cacheKey))
                    : new TextRef("prompt." + kind);
                _labels.Add(cacheKey, label);
            }
            return label;
        }

        private static string TargetId(int index)
        {
            return s_indexIds[index];
        }
    }
}
