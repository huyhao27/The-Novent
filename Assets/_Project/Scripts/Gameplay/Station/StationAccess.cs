using System;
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

        public StationAccess(Func<IExpedition> expedition, Func<ITrade> trade)
        {
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _trade = trade ?? throw new ArgumentNullException(nameof(trade));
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
