using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>The paid services: offer, accept, decline, the three small games and their own clock (B10).</summary>
    public sealed class ServiceDesk
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;
        private readonly ServiceMaker _maker;
        private readonly double _chargeSpeed;
        private readonly double _mistakePause;

        public ServiceDesk(SessionState state)
        {
            _state = state;
            _maker = new ServiceMaker(state);
            _chargeSpeed = ServiceMaker.Exact(state.Settings.ChargePerSecond);
            _mistakePause = ServiceMaker.Exact(state.Settings.MistakePause);
        }

        public void Offer(Ship ship, ServiceTiming timing)
        {
            var chance = timing == ServiceTiming.BeforeDelivery
                ? _state.Balance.PreServiceChance
                : _state.Balance.PostServiceChance;
            if (_state.HasServices && _state.Random.Value() < chance)
            {
                ship.Service = _maker.Make(ship.Dock, timing, ship.Item.Product.ProductId) ?? ship.Service;
            }
        }

        public bool Accept(Ship ship)
        {
            if (ship?.Service == null || ship.Service.State != ServiceState.Offered)
            {
                return false;
            }
            ship.Service.State = ServiceState.Accepted;
            _state.Stats.ServicesAccepted++;
            EventBus<TradeServiceStartedEvent>.Publish(new TradeServiceStartedEvent(ship.Dock, ship.Service.Kind));
            return true;
        }

        public bool Decline(Ship ship)
        {
            if (ship?.Service == null || ship.Service.State != ServiceState.Offered)
            {
                return false;
            }
            if (ship.Service.Timing == ServiceTiming.AfterDelivery)
            {
                Leave(ship);
            }
            else
            {
                ship.Service.State = ServiceState.Declined;
            }
            return true;
        }

        /// <summary>One step of holding at the charger.</summary>
        public void Charge(Ship ship, double deltaTime)
        {
            var service = Accepted(ship, ServiceKind.Recharge);
            if (service != null && !service.IsPaused)
            {
                service.Charge = System.Math.Min(1d, service.Charge + _chargeSpeed * deltaTime);
            }
        }

        /// <param name="hasLeft">Walked off or did something else: the charge is lost without being judged.</param>
        public void StopCharging(Ship ship, bool hasLeft)
        {
            var service = Accepted(ship, ServiceKind.Recharge);
            if (service == null || service.Charge <= 0d)
            {
                return;
            }
            if (hasLeft)
            {
                service.Charge = 0d;
            }
            else if (service.Charge >= service.ZoneFrom && service.Charge <= service.ZoneTo)
            {
                Finish(ship);
            }
            else
            {
                service.Charge = 0d;
                _maker.MoveZone(service);
                Miss(ship);
            }
        }

        public bool Seal(Ship ship, int leak)
        {
            var service = Accepted(ship, ServiceKind.Hull);
            if (service == null || leak < 0 || leak >= service.Leaks.Length || service.Leaks[leak].IsSealed)
            {
                return false;
            }
            service.Leaks[leak].IsSealed = true;
            var done = service.SealedLeaks;
            EventBus<TradeServiceStepEvent>.Publish(
                new TradeServiceStepEvent(ship.Dock, service.Kind, done, service.Leaks.Length));
            if (done == service.Leaks.Length)
            {
                Finish(ship);
            }
            return true;
        }

        /// <param name="module">1-based.</param>
        /// <returns>False when the pick did not count: no board, paused, or no such module.</returns>
        public bool PickModule(Ship ship, int module)
        {
            var service = Accepted(ship, ServiceKind.Diagnosis);
            if (service == null || service.IsPaused || module < 1 || module > _state.Settings.Modules)
            {
                return false;
            }
            if (module == service.FaultyModule)
            {
                Finish(ship);
            }
            else
            {
                service.WrongModule = module;
                Miss(ship);
            }
            return true;
        }

        /// <summary>Counts down the moment after a mistake.</summary>
        public void StepPause(Ship ship, double deltaTime)
        {
            if (ship.Service != null && ship.Service.IsPaused)
            {
                ship.Service.Pause -= deltaTime;
            }
        }

        /// <summary>The post-delivery clock; only an accepted service costs reputation.</summary>
        public void Wait(Ship ship, double deltaTime)
        {
            ship.Service.Left -= deltaTime;
            if (ship.Service.Left > Epsilon)
            {
                return;
            }
            if (ship.Service.State == ServiceState.Accepted)
            {
                _state.Stats.ReputationChange += _state.Balance.ServiceFailureRp;
            }
            Leave(ship);
        }

        public void Leave(Ship ship)
        {
            ship.State = ShipState.Undocking;
            ship.Timer = _state.Balance.UndockingDuration;
            ship.Service = null;
            EventBus<TradeShipLeftEvent>.Publish(new TradeShipLeftEvent(ship.Dock));
        }

        private void Finish(Ship ship)
        {
            var service = ship.Service;
            _state.Stats.ServicePay += _state.Balance.ServiceReward;
            _state.Stats.ReputationChange += _state.Balance.ServiceSuccessRp;
            _state.Stats.ServicesDone++;
            _state.History.MarkFinished(service.Kind);
            service.State = ServiceState.Done;
            EventBus<TradeServiceDoneEvent>.Publish(
                new TradeServiceDoneEvent(ship.Dock, service.Kind, _state.Balance.ServiceReward));
            if (service.Timing == ServiceTiming.AfterDelivery)
            {
                Leave(ship);
            }
        }

        private void Miss(Ship ship)
        {
            ship.Service.Pause = _mistakePause;
            EventBus<TradeServiceMistakeEvent>.Publish(new TradeServiceMistakeEvent(ship.Dock, ship.Service.Kind));
        }

        private static ShipService Accepted(Ship ship, ServiceKind kind)
        {
            var service = ship?.Service;
            return service != null && service.Kind == kind && service.State == ServiceState.Accepted ? service : null;
        }
    }
}
