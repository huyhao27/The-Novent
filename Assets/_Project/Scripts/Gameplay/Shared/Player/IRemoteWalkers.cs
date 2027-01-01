using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Player
{
    public interface IRemoteWalker : IWalker
    {
        string CharacterId { get; }

        /// <summary>GameScene name.</summary>
        string Place { get; }

        string StationRoom => null;
    }

    /// <summary>The other players on foot.</summary>
    public interface IRemoteWalkers
    {
        IReadOnlyList<IRemoteWalker> All { get; }
    }
}
