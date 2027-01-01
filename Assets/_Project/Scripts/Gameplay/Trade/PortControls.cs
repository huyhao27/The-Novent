using Novent.Gameplay.Shared.Flow;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>
    /// Puts the local walker in the port and turns what the player presses or holds into requests.
    /// Per machine; changes nothing shared itself.
    /// </summary>
    public sealed class PortControls : ITradePresence, ITradeBoard, IInteractionProvider
    {
        private const int Closed = -1;
        private const int Priority = InteractionPriority.Cache;

        // Ready-made target ids, so no string is built while collecting.
        private static readonly string[] s_indexIds = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        // By ServiceKind.
        private static readonly TextRef[] s_serviceLabels =
        {
            new("prompt.trade-service.recharge"), new("prompt.trade-service.hull"), new("prompt.trade-service.diagnosis")
        };

        private readonly TradeService _trade;
        private readonly IWalker _walker;
        private readonly IInteractions _interactions;
        private readonly IPlayerCommands _commands;
        private readonly IRequestChannel _requests;
        private readonly TradeSettings _settings;
        private readonly TradeBalance _balance;
        private readonly IRemoteWalkers _remoteWalkers;
        private readonly Dictionary<string, TextRef> _labels = new();
        private bool _isWorking;
        private TradeWork _work;
        private int _workDock;
        private TradeWork? _soundHold;
        private int _soundDock;

        public PortControls(TradeService trade, IWalker walker, IInteractions interactions,
            IPlayerCommands commands, IRequestChannel requests, TradeSettings settings, TradeBalance balance,
            IRemoteWalkers remoteWalkers = null)
        {
            _trade = trade;
            _walker = walker;
            _interactions = interactions;
            _commands = commands;
            _requests = requests;
            _settings = settings;
            _balance = balance;
            _remoteWalkers = remoteWalkers;
        }

        public int Dock { get; private set; } = Closed;

        public bool IsOpen => Dock != Closed;

        public bool HasServicePrompt
        {
            get
            {
                var session = (TradeSession)_trade.Session;
                var action = session?.ActionAt(_walker.Owner, session.Nearest(_walker.Position));
                return IsOpen || action is TradeInteractionKinds.Accept or TradeInteractionKinds.Service;
            }
        }

        public void Pick(int module)
        {
            if (IsOpen)
            {
                _requests.Send(new PickModuleRequest { Dock = Dock, Module = module });
            }
        }

        public void Close()
        {
            Dock = Closed;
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
            Detach();
            _interactions.Cancel();
            _interactions.SetActor(null);
            _walker.Leave();
        }

        public void Detach()
        {
            _isWorking = false;
            _soundHold = null;
            Close();
            _interactions.RemoveProvider(this);
        }

        public void Step()
        {
            SyncWork();
            var session = (TradeSession)_trade.Session;
            _walker.IsCarrying = session?.Hand(_walker.Owner) != null;
            if (session == null)
            {
                return;
            }
            var command = _commands.Current;
            var spot = session.Nearest(_walker.Position);
            if (command.DeclinePressed && spot.Kind == PortSpotKind.Dock)
            {
                _requests.Send(new DeclineServiceRequest { Dock = spot.Index });
            }
            if (IsOpen && !IsBoardAt(session, session.Nearest(_walker.Position)))
            {
                Close();
            }
            if (command.Digit > 0)
            {
                Pick(command.Digit);
            }
        }

        public bool IsInReach(PlayerId sender, PortSpotKind kind, int index)
        {
            return TryPosition(sender, out var position) && ((TradeSession)_trade.Session).IsInReach(position, kind, index);
        }

        public bool IsLeakInReach(PlayerId sender, int dock, int leak)
        {
            return TryPosition(sender, out var position) && ((TradeSession)_trade.Session).IsLeakInReach(position, dock, leak);
        }

        public bool IsInReachForModuleOrWaste(PlayerId sender, PortSpotKind kind, int index)
        {
            return IsInReach(sender, kind, index);
        }

        private bool TryPosition(PlayerId sender, out Vector2 position)
        {
            if (sender == _walker.Owner)
            {
                position = _walker.Position;
                return true;
            }
            if (_remoteWalkers != null)
            {
                foreach (var walker in _remoteWalkers.All)
                {
                    if (walker.Owner == sender && walker.IsActive
                        && walker.Place == nameof(GameScene.Port))
                    {
                        position = walker.ReportedPosition;
                        return true;
                    }
                }
            }
            position = default;
            return false;
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            var session = (TradeSession)_trade.Session;
            if (session == null)
            {
                return;
            }
            var spot = session.Nearest(actor.Position);
            var kind = session.ActionAt(actor.Owner, spot);
            if (kind == null)
            {
                return;
            }
            options.Add(new InteractionOption(kind, TargetId(spot.Index), spot.Position, Priority,
                HoldSeconds(session, kind, spot), InteractionButton.Interact, InteractionInterrupts.None, null,
                Label(session, kind, spot)));
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            var session = (TradeSession)_trade.Session;
            if (session == null)
            {
                return false;
            }
            var spot = session.Nearest(actor.Position);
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
                    _requests.Send(new DeliverProductRequest { Dock = index, OrderId = _trade.Session.Docks[index].Ship?.Order?.Id ?? 0 });
                    break;
                case TradeInteractionKinds.Accept:
                    _requests.Send(new AcceptServiceRequest { Dock = index });
                    if (ServiceAt(index)?.Kind == ServiceKind.Diagnosis)
                    {
                        Dock = index;
                    }
                    break;
                case TradeInteractionKinds.Service:
                    CompleteService(index, option.Position);
                    break;
                case TradeInteractionKinds.Dispose:
                    _requests.Send(new DisposeWasteRequest());
                    break;
                case TradeInteractionKinds.Reset:
                    _requests.Send(new ResetDockRequest { Dock = index });
                    break;
            }
        }

        // A charge ends by letting go, never by the hold running out, so only the other two get here.
        private void CompleteService(int dock, Vector2 position)
        {
            var service = ServiceAt(dock);
            if (service == null)
            {
                return;
            }
            if (service.Kind == ServiceKind.Diagnosis)
            {
                Dock = dock;
                return;
            }
            for (var i = 0; i < service.Leaks.Length; i++)
            {
                if (service.Leaks[i].Stand == position)
                {
                    _requests.Send(new SealLeakRequest { Dock = dock, Leak = i });
                    return;
                }
            }
        }

        // An offer still counts: a client that just accepted hears back from the host a little later.
        private bool IsBoardAt(TradeSession session, PortSpot spot)
        {
            if (spot.Kind != PortSpotKind.Dock || spot.Index != Dock || ServiceAt(Dock)?.Kind != ServiceKind.Diagnosis)
            {
                return false;
            }
            var action = session.ActionAt(_walker.Owner, spot);
            return action == TradeInteractionKinds.Accept || action == TradeInteractionKinds.Service;
        }

        private ShipService ServiceAt(int dock)
        {
            return ((TradeSession)_trade.Session)?.Docks[dock].Ship?.Service as ShipService;
        }

        // The rules follow cooling and charging step by step, so they need to know while the key is down.
        private void SyncWork()
        {
            var hold = _interactions.Hold;
            var kind = hold.HasValue ? hold.Value.Option.Kind : null;
            var dock = kind == TradeInteractionKinds.Service ? hold.Value.Option.TargetId[0] - '0' : 0;
            var serviceKind = kind == TradeInteractionKinds.Service ? ServiceAt(dock)?.Kind : null;
            if (_trade.IsGuest)
            {
                SyncSoundHold(kind == TradeInteractionKinds.Dispose ? TradeWork.WasteSound
                    : serviceKind == ServiceKind.Hull ? TradeWork.HullSound : null, dock);
            }
            var isCharging = serviceKind == ServiceKind.Recharge;
            var isWorking = kind == TradeInteractionKinds.Cool || isCharging;
            var work = isCharging ? TradeWork.Service : TradeWork.Cooling;
            if (isWorking == _isWorking && (!isWorking || (work == _work && dock == _workDock)))
            {
                return;
            }
            var hasLeft = !isWorking && !IsStillAtWork();
            _isWorking = isWorking;
            _work = isWorking ? work : _work;
            _workDock = isWorking ? dock : _workDock;
            _requests.Send(new SetTradeWorkRequest
            {
                Work = _work, Dock = _workDock, IsActive = isWorking, HasLeft = hasLeft
            });
        }

        private void SyncSoundHold(TradeWork? work, int dock)
        {
            if (work == _soundHold && (!work.HasValue || dock == _soundDock))
            {
                return;
            }
            _requests.Send(new SetTradeWorkRequest
            {
                Work = work ?? _soundHold.Value,
                Dock = work.HasValue ? dock : _soundDock,
                IsActive = work.HasValue
            });
            _soundHold = work;
            _soundDock = dock;
        }

        // The hold ended but could go on from here: the key was let go.
        private bool IsStillAtWork()
        {
            var session = (TradeSession)_trade.Session;
            if (session == null || _work != TradeWork.Service)
            {
                return true;
            }
            var spot = session.Nearest(_walker.Position);
            return spot.Kind == PortSpotKind.Dock && spot.Index == _workDock
                && session.ActionAt(_walker.Owner, spot) == TradeInteractionKinds.Service;
        }

        // Holds the rules follow ask for more than they need; the option disappears as soon as they are done.
        private float HoldSeconds(TradeSession session, string kind, PortSpot spot)
        {
            switch (kind)
            {
                case TradeInteractionKinds.Dispose:
                    return (float)_balance.DisposalDuration;
                case TradeInteractionKinds.Reset:
                    return (float)_balance.ResetDuration;
                case TradeInteractionKinds.Cool:
                    return (float)(_balance.MaxHeat / _balance.ManualCooling) + _settings.HoldMargin;
                case TradeInteractionKinds.Service when ServiceAt(spot.Index).Kind == ServiceKind.Recharge:
                    // No ship waits that long: only letting go ends it.
                    return session.Duration;
                case TradeInteractionKinds.Service when ServiceAt(spot.Index).Kind == ServiceKind.Hull:
                    return _settings.SealSeconds;
                default:
                    return 0f;
            }
        }

        private TextRef Label(TradeSession session, string kind, PortSpot spot)
        {
            if (kind == TradeInteractionKinds.Service)
            {
                return s_serviceLabels[(int)ServiceAt(spot.Index).Kind];
            }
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
