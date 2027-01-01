using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Orders: what a ship asks for, patience, delivery, failure (B4, B5, B8).</summary>
    public sealed class OrderDesk
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;
        private readonly ServiceDesk _services;
        private readonly List<string> _families = new();
        private readonly List<MenuItem> _qualities = new();
        private int _lastOrderId;

        public OrderDesk(SessionState state, ServiceDesk services)
        {
            _state = state;
            _services = services;
        }

        /// <summary>True while some portion of the menu is not yet spoken for.</summary>
        public bool HasPortion => _state.Menu.Exists(item => item.Remaining > 0);

        public void Place(Ship ship, int dock)
        {
            var item = ship.Item;
            var patience = _state.Balance.BasePatience * _state.Spread(_state.Balance.PatienceVariation);
            var order = new Order(++_lastOrderId, dock, item, patience);
            _state.Orders.Add(order);
            _state.Stats.OrdersTaken++;
            ship.State = ShipState.Waiting;
            ship.Order = order;
            _services.Offer(ship, ServiceTiming.BeforeDelivery);
        }

        public void Wait(Ship ship, double deltaTime)
        {
            var order = ship.Order;
            order.Left -= deltaTime;
            if (order.Left > Epsilon)
            {
                return;
            }
            // The tutorial trader simply orders again (G51).
            if (_state.IsTutorial)
            {
                order.Left = order.Max;
                return;
            }
            Fail(order);
            _services.Leave(ship);
        }

        /// <summary>Gives the slot back and, outside the tutorial, takes the reputation.</summary>
        public void Fail(Order order)
        {
            Drop(order);
            if (!_state.IsTutorial)
            {
                _state.Stats.ReputationChange += _state.Balance.OrderFailureRp;
            }
        }

        public bool Deliver(PlayerId player, int dock)
        {
            var ship = _state.Docks[dock].Ship;
            var order = ship?.Order;
            // A wrong product stays in the hand, no penalty (G33).
            var product = _state.Hand(player);
            if (order == null || product != order.ProductKey)
            {
                if (order != null && product != null)
                {
                    EventBus<TradeDeliveryRejectedEvent>.Publish(new TradeDeliveryRejectedEvent(player, dock));
                }
                return false;
            }
            var price = order.Item.Product.Price;
            var left = System.Math.Max(0d, order.Left / order.Max);
            var stats = _state.Stats;
            _state.Hands.Remove(player);
            stats.Goods += price;
            if (!_state.IsTutorial)
            {
                stats.Tips += (int)System.Math.Floor(price * _state.Balance.MaxTipRatio * left + 0.5d);
            }
            stats.OrdersDelivered++;
            stats.ReputationChange += _state.Balance.OrderSuccessRp
                + (left >= _state.Balance.FastDeliveryRatio ? _state.Balance.FastDeliveryRp : 0);
            Drop(order);
            order.Item.Sold++;
            ship.Order = null;
            ship.IsRepaired = true;
            ship.State = ShipState.Served;
            ship.Timer = 0d;
            EventBus<TradeShipServedEvent>.Publish(new TradeShipServedEvent(dock, (float)left));

            // An accepted pre-delivery service carries over with its own clock.
            if (ship.Service != null && ship.Service.State == ServiceState.Accepted)
            {
                ship.Service.Timing = ServiceTiming.AfterDelivery;
                return true;
            }
            ship.Service = null;
            _services.Offer(ship, ServiceTiming.AfterDelivery);
            if (ship.Service != null)
            {
                return true;
            }
            ship.Timer = !_state.IsTutorial ? _state.Balance.RepairedStay
                : _state.HasInterpreter ? _state.Balance.TutorialStay
                : _state.Balance.TutorialPayBubble + _state.Balance.TutorialPictureBubble;
            return true;
        }

        private void Drop(Order order)
        {
            _state.Orders.Remove(order);
            order.Item.Reserved--;
            var ship = _state.Docks[order.Dock].Ship;
            if (ship != null && ship.Order == order)
            {
                ship.Order = null;
            }
        }

        /// <summary>What the next ship called will ask for; null when every portion is spoken for.</summary>
        // Family first, then quality, so four qualities of one species are not called four times as often (G20).
        public MenuItem Pick()
        {
            _families.Clear();
            foreach (var item in _state.Menu)
            {
                if (item.Remaining > 0 && !_families.Contains(item.Product.ProductId))
                {
                    _families.Add(item.Product.ProductId);
                }
            }
            if (_families.Count == 0)
            {
                return null;
            }
            var family = _families[Index(_families.Count)];
            _qualities.Clear();
            foreach (var item in _state.Menu)
            {
                if (item.Remaining > 0 && item.Product.ProductId == family)
                {
                    _qualities.Add(item);
                }
            }
            return _qualities[Index(_qualities.Count)];
        }

        private int Index(int count)
        {
            return System.Math.Min(count - 1, (int)(_state.Random.Value() * count));
        }
    }
}
