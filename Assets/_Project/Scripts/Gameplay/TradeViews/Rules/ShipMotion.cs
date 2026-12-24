using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// How far a ship is from its berth, from the time its move has left. The rules only tell the time
    /// left, so the first look at a move counts as its whole length.
    /// </summary>
    public sealed class ShipMotion
    {
        private int _shipId = -1;
        private ShipState _state;
        private float _total;

        /// <returns>0 at the berth, 1 fully away.</returns>
        public float Read(ITradeShip ship)
        {
            if (ship.Id != _shipId || ship.State != _state)
            {
                _shipId = ship.Id;
                _state = ship.State;
                _total = ship.TimeLeft;
            }
            if (_total <= 0f)
            {
                return 0f;
            }
            switch (ship.State)
            {
                case ShipState.Docking:
                    return ship.TimeLeft / _total;
                case ShipState.Undocking:
                    return 1f - ship.TimeLeft / _total;
                default:
                    return 0f;
            }
        }
    }
}
