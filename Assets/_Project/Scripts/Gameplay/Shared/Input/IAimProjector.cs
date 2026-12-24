using UnityEngine;

namespace Novent.Gameplay.Shared.Input
{
    /// <summary>Turns the pointer and the screen axes into the play plane. Registered by the live camera.</summary>
    public interface IAimProjector
    {
        /// <summary>Camera heading around world up, degrees. Up on screen is this direction.</summary>
        float YawDegrees { get; }

        bool TryGetPointerOnPlane(Vector2 screenPoint, out Vector2 planePoint);
    }
}
