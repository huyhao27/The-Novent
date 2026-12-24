using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>What the camera keeps in view. Read once per frame, so return the drawn position, not the last step's.</summary>
    public interface ICameraTarget
    {
        Vector2 Position { get; }

        /// <summary>Extra slide of the view, for example towards the aim of a long-range tool; zero = none.</summary>
        Vector2 LookAhead { get; }
    }
}
