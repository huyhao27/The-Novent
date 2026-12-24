using System;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    [Serializable]
    public sealed class ShipPortrait
    {
        [Tooltip("Trader profile, e.g. TA01.")]
        public string ShipTypeId;
        [Tooltip("Visual catalog id of the face.")]
        public string VisualId;

        public ShipPortrait()
        {
        }

        public ShipPortrait(string shipTypeId, string visualId)
        {
            ShipTypeId = shipTypeId;
            VisualId = visualId;
        }
    }
}
