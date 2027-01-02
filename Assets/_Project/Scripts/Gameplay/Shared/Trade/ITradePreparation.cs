using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Trade
{
    public interface ITradePreparation
    {
        bool IsCoop { get; }
        IReadOnlyList<MenuLine> Draft { get; }
        int MenuRevision { get; }
        int ReadyCount { get; }
        int CrewCount { get; }
        bool IsReady { get; }
        int SkipRevision { get; }
        bool IsSkipPending { get; }
        bool HasVotedToSkip { get; }
        bool IsReadyToSleep { get; }
    }
}
