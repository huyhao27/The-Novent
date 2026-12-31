using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The ship of Elonko or Trumbo while he calls during a session. It waits outside the floor, beyond dock 3.</summary>
    public sealed class VipShipView
    {
        // From the middle of the floor, u: CHO_DAU in render/canh-vip.mjs of web 164.
        private static readonly Vector2 s_place = new(7f, -5f);

        private readonly IVipTrade _vip;
        private readonly ISpriteView _ship;
        private string _guest;

        public VipShipView(PortKit kit, IPortLayout layout, IVipTrade vip)
        {
            _vip = vip;
            _ship = kit.CreateSprite(new Vector2(2.4f, 1.2f), 0.7f);
            _ship.SetPosition(layout.Floor.center + s_place);
            _ship.SetVisible(false);
        }

        public void Refresh()
        {
            var guest = _vip?.VisitingGuestId;
            if (guest == _guest)
            {
                return;
            }
            _guest = guest;
            if (guest != null)
            {
                _ship.Show(DockView.ShipIdPrefix + (guest == VipOrder.Elonko ? "Elonko" : "Trumbo"), VisualStates.Default);
            }
            _ship.SetVisible(guest != null);
        }
    }
}
