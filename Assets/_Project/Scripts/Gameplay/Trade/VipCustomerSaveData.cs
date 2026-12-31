using System;

namespace Novent.Gameplay.Trade
{
    [Serializable]
    public sealed class VipCustomerSaveData
    {
        public VipOrderStep step;
        public int metDay;
        public int seenDay;
        public int lastVisitSession;
        public int visits;
    }
}
