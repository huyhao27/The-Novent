using System;

namespace Novent.Gameplay.Shared.Trade
{
    [Serializable]
    public struct EditTradeMenuRequest
    {
        public int Day;
        public int Revision;
        public MenuLine[] Menu;
    }
}
