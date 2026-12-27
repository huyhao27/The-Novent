using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using UnityEngine;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>One pair of hands in the port: walks to the most urgent spot and does what it offers.</summary>
    internal sealed class PortWorker
    {
        private const float DisposeAt = 75f;
        private const float CoolAt = 55f;
        private const float CooledAt = 10f;
        private const float LimitSeconds = 420f;

        // The walker cannot stand closer to the edge of the floor.
        private const float EdgeInset = 0.45f;

        private readonly AutoplayGame _game;
        private readonly Navigator _ways;
        private readonly List<Vector2> _path = new();
        private Vector2 _target;
        private int _index;
        private bool _isCooling;

        public PortWorker(AutoplayGame game)
        {
            _game = game;
            _ways = new Navigator(((TradeService)game.Trade).Port.Geometry);
        }

        /// <summary>Works until the port closes. False when it never does.</summary>
        public bool Work()
        {
            var end = _game.Seconds + LimitSeconds;
            _target = _game.Walker.Position;
            while (_game.Trade.Session != null)
            {
                if (_game.Seconds > end)
                {
                    return false;
                }
                var kind = Choose(_game.Trade.Session, out var place, out var index);
                Walk(kind, place, index);
            }
            _game.Step(default);
            return true;
        }

        private void Walk(string kind, Vector2 place, int index)
        {
            var command = new PlayerCommand();
            if (kind == TradeInteractionKinds.Service && IsOffered(kind, index))
            {
                Serve(ref command, index);
            }
            else if (kind != null && IsOffered(kind, index))
            {
                command.InteractHeld = _game.CanHold(InteractionButton.Interact);
            }
            else
            {
                command.Move = Along(place);
            }
            _game.Step(command);
        }

        private void Serve(ref PlayerCommand command, int index)
        {
            var service = _game.Trade.Session.Docks[index].Ship.Service;
            var canHold = _game.CanHold(InteractionButton.Interact);
            switch (service.Kind)
            {
                case ServiceKind.Recharge:
                    command.InteractHeld = canHold && service.Progress < (service.ZoneStart + service.ZoneEnd) / 2f;
                    break;
                case ServiceKind.Hull:
                    command.InteractHeld = canHold;
                    break;
                default:
                    var board = (ITradeBoard)((TradeService)_game.Trade).Presence;
                    if (board.IsOpen)
                    {
                        command.Digit = service.IsPaused ? 0 : service.FaultyModule;
                    }
                    else
                    {
                        command.InteractHeld = canHold;
                    }
                    break;
            }
        }

        private static Vector2 FirstLeak(ITradeService service, Rect floor, Vector2 dock)
        {
            foreach (var leak in service.Leaks)
            {
                if (!leak.IsSealed)
                {
                    return new Vector2(
                        Mathf.Clamp(leak.Stand.x, floor.xMin + EdgeInset, floor.xMax - EdgeInset),
                        Mathf.Clamp(leak.Stand.y, floor.yMin + EdgeInset, floor.yMax - EdgeInset));
                }
            }
            return dock;
        }

        private string Choose(ITradeSession session, out Vector2 place, out int index)
        {
            var layout = _game.Trade.Layout;
            index = 0;
            var hand = session.Hand(PlayerId.Local);
            if (hand != null)
            {
                foreach (var dock in session.Docks)
                {
                    if (dock.Ship?.Order?.ProductKey == hand)
                    {
                        index = dock.Index;
                        place = layout.Dock(index);
                        return TradeInteractionKinds.Deliver;
                    }
                }
                place = layout.Stash;
                return TradeInteractionKinds.Stash;
            }
            for (var slot = 0; slot < session.Counter.Count; slot++)
            {
                if (IsOrdered(session, session.Counter[slot]))
                {
                    index = slot;
                    place = layout.Counter(slot);
                    return TradeInteractionKinds.Take;
                }
            }
            _isCooling = session.HasMaintenance && session.Heat > (_isCooling ? CooledAt : CoolAt);
            if (_isCooling)
            {
                place = layout.Cooling;
                return TradeInteractionKinds.Cool;
            }
            if (session.HasMaintenance && session.Waste >= DisposeAt)
            {
                place = layout.Waste;
                return TradeInteractionKinds.Dispose;
            }
            foreach (var dock in session.Docks)
            {
                var service = dock.Ship?.Service?.State;
                index = dock.Index;
                place = layout.Dock(index);
                if (dock.NeedsReset)
                {
                    return TradeInteractionKinds.Reset;
                }
                if (service == ServiceState.Offered)
                {
                    return TradeInteractionKinds.Accept;
                }
                if (service == ServiceState.Accepted)
                {
                    place = FirstLeak(dock.Ship.Service, layout.Floor, place);
                    return TradeInteractionKinds.Service;
                }
            }
            index = 0;
            place = layout.Counter(1) + new Vector2(1.2f, 0f);
            return null;
        }

        private Vector2 Along(Vector2 place)
        {
            var position = _game.Walker.Position;
            if (place != _target)
            {
                _target = place;
                _index = 0;
                _ways.Survey(position);
                _ways.TryGetPath(place, _path);
            }
            while (_index + 1 < _path.Count && Vector2.Distance(position, _path[_index]) < 0.2f)
            {
                _index++;
            }
            return _path.Count == 0 ? Vector2.zero : Vector2.ClampMagnitude((_path[_index] - position) * 4f, 1f);
        }

        private bool IsOffered(string kind, int index)
        {
            foreach (var prompt in _game.Interactions.Prompts)
            {
                if (prompt.Button == InteractionButton.Interact)
                {
                    return prompt.Kind == kind && prompt.TargetId == index.ToString();
                }
            }
            return false;
        }

        private static bool IsOrdered(ITradeSession session, string key)
        {
            foreach (var order in session.Orders)
            {
                if (key != null && order.ProductKey == key)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
