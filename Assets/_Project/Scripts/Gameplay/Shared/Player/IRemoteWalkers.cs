using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    public interface IRemoteWalker : IWalker
    {
        string CharacterId { get; }

        /// <summary>GameScene name.</summary>
        string Place { get; }

        string StationRoom => null;

        /// <summary>The position sent by the peer before visual interpolation.</summary>
        Vector2 ReportedPosition => Position;
    }

    /// <summary>The other players on foot.</summary>
    public interface IRemoteWalkers
    {
        IReadOnlyList<IRemoteWalker> All { get; }
    }
}
