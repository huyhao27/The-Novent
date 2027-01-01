using UnityEngine;

namespace Novent.Gameplay.Shared.Input
{
    /// <summary>
    /// The local player's input, by context. Get it with Services.Get&lt;IGameInput&gt;(); never
    /// reference the Input module directly. Per machine: input is never shared state.
    /// </summary>
    public interface IGameInput
    {
        /// <summary>The context receiving input now (UI while any panel is open).</summary>
        InputContext Context { get; }

        /// <summary>Context to use when no panel is open: Flight outside, Walk in the station, UI in menus.</summary>
        void SetBaseContext(InputContext context);

        /// <summary>A panel opened. Input switches to UI until every pushed panel is popped.</summary>
        void PushUI();

        /// <summary>A panel closed. Returns false (and changes nothing) when no panel was pushed.</summary>
        bool PopUI();

        /// <summary>Move of the live context; zero in UI.</summary>
        Vector2 Move { get; }

        /// <summary>Pointer position in screen pixels; zero in a context without a pointer.</summary>
        Vector2 PointerPosition { get; }

        /// <summary>Raw right-stick axes in Flight, before the Input System stick dead zone.</summary>
        Vector2 AimStick => Vector2.zero;

        /// <summary>A real mouse move or primary click in Flight.</summary>
        bool DidUseAimPointer => false;

        /// <summary>Mouse wheel this frame, positive = wheel up.</summary>
        float Scroll { get; }

        bool IsHeld(InputCommand command);

        /// <summary>True only in the frame the button went down.</summary>
        bool WasPressed(InputCommand command);

        /// <summary>1–6 when that number key went down this frame, else 0. On foot only: outside they pick tools.</summary>
        int DigitPressed { get; }

        bool IsCameraFilmBlocking => false;

        bool WasCameraFilmSkipPressed => false;

        void SetCameraFilmInput(bool isPlaying) { }
    }
}
