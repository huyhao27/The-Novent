using System;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    [Serializable]
    public sealed class TradeSaveData
    {
        public const string Key = "trade";

        public int reputation;
        public int highestRank = 1;
        public int sessionsPlayed;
        public VipCustomerSaveData elonko = new();
        public VipCustomerSaveData trumbo = new();
        public string vipSceneId;
        public bool elonkoUsedThreeStarSpecimen;

        /// <summary>One bit per ServiceKind a ship has asked for: each is met once before chance decides.</summary>
        public int servicesSeen;

        /// <summary>One bit per ServiceKind the crew has finished: those need no more explaining.</summary>
        public int servicesFinished;

        /// <summary>Saved true means the game was left mid-session.</summary>
        public bool isSessionOpen;

        public bool HasSeen(ServiceKind kind)
        {
            return (servicesSeen & Bit(kind)) != 0;
        }

        public void MarkSeen(ServiceKind kind)
        {
            servicesSeen |= Bit(kind);
        }

        public bool HasFinished(ServiceKind kind)
        {
            return (servicesFinished & Bit(kind)) != 0;
        }

        public void MarkFinished(ServiceKind kind)
        {
            servicesFinished |= Bit(kind);
        }

        private static int Bit(ServiceKind kind)
        {
            return 1 << (int)kind;
        }
    }
}
