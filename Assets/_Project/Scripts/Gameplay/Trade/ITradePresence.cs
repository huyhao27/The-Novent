using Novent.Core.Session;

namespace Novent.Gameplay.Trade
{
    /// <summary>The local player's body in the port, apart from the rules so they run without one.</summary>
    public interface ITradePresence
    {
        bool HasServicePrompt { get; }

        void Enter();

        void Leave();

        /// <summary>Called every step of an open session, before the rules advance.</summary>
        void Step();

        /// <summary>True when the sender is close enough, or is a player this machine cannot locate.</summary>
        bool IsInReach(PlayerId sender, PortSpotKind kind, int index);

        bool IsInReachForModuleOrWaste(PlayerId sender, PortSpotKind kind, int index) => IsInReach(sender, kind, index);

        bool IsLeakInReach(PlayerId sender, int dock, int leak);
    }
}
