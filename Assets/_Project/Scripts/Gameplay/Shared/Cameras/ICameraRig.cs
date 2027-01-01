using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>
    /// The live game camera, the same in the station, the port and outside. Registered in Services by
    /// the camera of the loaded scene; views tell it what to follow and when to shake.
    /// </summary>
    public interface ICameraRig
    {
        /// <summary>Plane point in the middle of the screen, without shake.</summary>
        Vector2 Focus { get; }

        /// <summary>Half width and half height of the picture, u on screen.</summary>
        Vector2 HalfView { get; }

        Vector2 NormalHalfView => HalfView;
        Vector2 NormalFocus => Focus;

        /// <summary>Follows the target from now on; null = stay where it is.</summary>
        void Follow(ICameraTarget target);

        /// <summary>Jumps to the target, for the first frame and after a teleport.</summary>
        void Snap();

        /// <summary>Keeps the middle of the screen inside this area; null = no limit.</summary>
        void SetBounds(Rect? bounds);

        /// <summary>Half of the view height, u. Zero or less = the scene's default.</summary>
        /// <param name="seconds">Time to ease into it; 0 = at once.</param>
        void SetSize(float size, float seconds = 0f);

        /// <summary>Trembles, fading out. A weaker shake never cuts a stronger one short.</summary>
        void Shake(float distance, float seconds);

        /// <summary>One push along the play plane that springs back, for recoil and hits.</summary>
        void Kick(Vector2 offset, float seconds);

        /// <summary>Closes in on a creature being captured. Call every frame while the beam holds it.</summary>
        void Hold(in CaptureShot shot);

        /// <summary>The beam holds nothing any more; safe to call every frame.</summary>
        void LetGo(bool isCaught);
    }
}
