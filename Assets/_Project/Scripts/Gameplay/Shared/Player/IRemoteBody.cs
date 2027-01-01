using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>What a flyer driven from another machine knows about its looks.</summary>
    public interface IRemoteBody
    {
        string CharacterId { get; }

        string ToolId { get; }

        int ToolLevel { get; }

        Vector2 Aim { get; }

        bool IsAiming { get; }
    }
}
