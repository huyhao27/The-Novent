using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Station
{
    /// <summary>
    /// Asks the trip and the port directly, so no "where is the crew" state of its own can go stale.
    /// Both install after the station, hence the lookups; either may be missing in a dev scene.
    /// </summary>
    public sealed class StationAccess : IStationAccess
    {
        private readonly Func<IExpedition> _expedition;
        private readonly Func<ITrade> _trade;

        private readonly Func<IStationReach> _reach;

        public StationAccess(Func<IExpedition> expedition, Func<ITrade> trade, Func<IStationReach> reach = null)
        {
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _trade = trade ?? throw new ArgumentNullException(nameof(trade));
            _reach = reach;
        }

        public Verdict CheckInside(PlayerId player, string roomId = null)
        {
            var inside = CheckInside();
            if (!inside.IsOk)
            {
                return inside;
            }
            var reach = _reach?.Invoke();
            return reach == null || reach.IsInReach(player, roomId) ? Verdict.Ok : Verdict.No("gear.too-far");
        }

        public Verdict CheckInside()
        {
            var expedition = _expedition();
            if (expedition?.LastResult is { IsAwaitingChoice: true })
            {
                return Verdict.No("station.choose-first");
            }
            if (expedition?.Current != null)
            {
                return Verdict.No("station.outside");
            }
            return _trade()?.Session != null ? Verdict.No("station.port-open") : Verdict.Ok;
        }
    }
}
