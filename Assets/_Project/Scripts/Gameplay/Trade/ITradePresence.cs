using Novent.Core.Session;

namespace Novent.Gameplay.Trade
{
    /// <summary>The local player's body in the port, apart from the rules so they run without one.</summary>
    public interface ITradePresence
    {
        bool HasServicePrompt { get; }

        void Enter();

        void Leave();

        void Detach() => Leave();

        /// <summary>Called every step of an open session, before the rules advance.</summary>
        void Step();

        /// <summary>True when the sender is within reach of the spot.</summary>
        bool IsInReach(PlayerId sender, PortSpotKind kind, int index);

        bool IsInReachForModuleOrWaste(PlayerId sender, PortSpotKind kind, int index) => IsInReach(sender, kind, index);

        bool IsLeakInReach(PlayerId sender, int dock, int leak);
    }
}
