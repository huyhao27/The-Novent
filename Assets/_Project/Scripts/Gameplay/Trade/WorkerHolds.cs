using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Who is holding at the cooling valve or at a ship's service. One worker per station.</summary>
    public sealed class WorkerHolds
    {
        private readonly List<Holder> _holders = new();

        private readonly struct Holder
        {
            public Holder(PlayerId player, TradeWork work, int dock)
            {
                Player = player;
                Work = work;
                Dock = dock;
            }

            public readonly PlayerId Player;
            public readonly TradeWork Work;
            public readonly int Dock;
        }

        public void Start(PlayerId player, TradeWork work, int dock)
        {
            Stop(player);
            foreach (var holder in _holders)
            {
                if (holder.Work == work && (work == TradeWork.Cooling || holder.Dock == dock))
                {
                    return;
                }
            }
            _holders.Add(new Holder(player, work, dock));
        }

        public void Stop(PlayerId player)
        {
            for (var i = _holders.Count - 1; i >= 0; i--)
            {
                if (_holders[i].Player == player)
                {
                    _holders.RemoveAt(i);
                }
            }
        }

        public void Step(double deltaTime, SessionState state, FabricatorLine fabricator, ServiceDesk services)
        {
            foreach (var holder in _holders)
            {
                if (holder.Work == TradeWork.Cooling)
                {
                    fabricator.Cool(deltaTime);
                    continue;
                }
                var ship = state.Docks[holder.Dock].Ship;
                if (ship?.Service != null && ship.Service.State == ServiceState.Accepted)
                {
                    services.Work(ship, deltaTime);
                }
            }
        }
    }
}
