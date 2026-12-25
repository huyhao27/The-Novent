using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Notices the moments of a ship's visit from its state, which is all the rules tell.</summary>
    public sealed class DockWatch
    {
        private const int Nobody = -1;

        private readonly float _retroSeconds;
        private int _shipId = Nobody;
        private ShipState _state;
        private int _beat;

        public DockWatch(float retroSeconds)
        {
            _retroSeconds = retroSeconds;
        }

        /// <param name="ship">Null = the dock is empty.</param>
        public DockMoment Read(ITradeShip ship, float time)
        {
            var beat = Mathf.FloorToInt(time / _retroSeconds);
            var isBeat = beat != _beat;
            _beat = beat;
            if (ship == null)
            {
                _shipId = Nobody;
                return DockMoment.None;
            }
            var isSame = ship.Id == _shipId;
            var before = _state;
            _shipId = ship.Id;
            _state = ship.State;
            if (!isSame)
            {
                // Seen for the first time: whatever it is doing did not just begin.
                return DockMoment.None;
            }
            if (ship.State == ShipState.Docking)
            {
                return isBeat ? DockMoment.Retro : DockMoment.None;
            }
            if (before == ShipState.Docking)
            {
                return DockMoment.Docked;
            }
            return ship.State == ShipState.Undocking && before != ShipState.Undocking ? DockMoment.Leaving : DockMoment.None;
        }
    }
}
