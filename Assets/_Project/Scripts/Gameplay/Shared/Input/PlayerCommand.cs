using UnityEngine;

namespace Novent.Gameplay.Shared.Input
{
    /// <summary>
    /// Everything the local player asked for in one simulation step. Presses are latched between steps,
    /// so a tap shorter than a step still counts once. Bots and tests fill it directly.
    /// </summary>
    public struct PlayerCommand
    {
        /// <summary>World-plane direction, length 0–1, already turned by the camera yaw.</summary>
        public Vector2 Move;

        /// <summary>World-plane aim point; valid when IsAiming.</summary>
        public Vector2 AimPoint;
        public bool IsAiming;

        /// <summary>World-plane offset from the player while the right stick is aiming; zero for mouse or inactive aim.</summary>
        public Vector2 StickAimOffset;

        /// <summary>The stick still owns aim after it goes neutral, until the mouse is used.</summary>
        public bool IsStickAimSource;

        public Vector2 AimOffsetFrom(Vector2 origin)
        {
            return StickAimOffset != Vector2.zero ? StickAimOffset : AimPoint - origin;
        }

        public bool RunHeld;
        public bool DashPressed;

        /// <summary>The local camera cleared input, including any queued dash.</summary>
        public bool IsInputReset;
        public bool InteractPressed;
        public bool InteractHeld;
        public bool RecallHeld;
        public bool BottleHeld;
        public bool DeclinePressed;

        /// <summary>Holding this shares Oxy with a teammate.</summary>
        public bool ShareHeld;

        public bool PingPressed;
        public bool FirePressed;
        public bool FireHeld;

        /// <summary>1–4 selects that belt slot; 0 = no change.</summary>
        public int Slot;

        /// <summary>1–6 for a number key pressed on foot, to choose from a list; 0 = none.</summary>
        public int Digit;

        /// <summary>Mouse wheel: -1, 0 or 1.</summary>
        public int SlotStep;
    }
}
