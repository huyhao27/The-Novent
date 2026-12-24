using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>The paid services: offer, accept, decline, work and their own clock (B10).</summary>
    public sealed class ServiceDesk
    {
        private const double Epsilon = 1e-9;

        private readonly SessionState _state;

        public ServiceDesk(SessionState state)
        {
            _state = state;
        }

        public void Offer(Ship ship, ServiceTiming timing)
        {
            var chance = timing == ServiceTiming.BeforeDelivery
                ? _state.Balance.PreServiceChance
                : _state.Balance.PostServiceChance;
            if (_state.HasServices && _state.Random.Value() < chance)
            {
                ship.Service = new ShipService(timing, _state.Balance.PostServicePatience);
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

        public void Work(Ship ship, double deltaTime)
        {
            var service = ship.Service;
            service.Done += deltaTime / _state.Balance.ServiceDuration;
            if (service.Done < 1d - Epsilon)
            {
                return;
            }
            _state.Stats.ServicePay += _state.Balance.ServiceReward;
            _state.Stats.ReputationChange += _state.Balance.ServiceSuccessRp;
            _state.Stats.ServicesDone++;
            service.State = ServiceState.Done;
            if (service.Timing == ServiceTiming.AfterDelivery)
            {
                Leave(ship);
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
        }
    }
}
