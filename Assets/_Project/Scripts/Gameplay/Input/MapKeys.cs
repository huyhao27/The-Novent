using System;
using Novent.Gameplay.Shared.Input;
using UnityEngine.InputSystem;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Zoom, drag and landmark keys of the world map. Apart from the input asset, whose Flight map stays
    /// live under the map and has other uses for some of these keys.
    /// </summary>
    public sealed class MapKeys : IMapKeys, IDisposable
    {
        private readonly InputAction _zoomIn = Button(
            "MapZoomIn", "<Keyboard>/equals", "<Keyboard>/numpadPlus", "<Gamepad>/rightTrigger");
        private readonly InputAction _zoomOut = Button(
            "MapZoomOut", "<Keyboard>/minus", "<Keyboard>/numpadMinus", "<Gamepad>/leftTrigger");
        private readonly InputAction _whole = Button("MapWhole", "<Keyboard>/0", "<Keyboard>/numpad0");
        // Up on the pad's cross closes the map, so only down goes on.
        private readonly InputAction _next = Button(
            "MapNext", "<Keyboard>/rightArrow", "<Keyboard>/downArrow", "<Gamepad>/dpad/right", "<Gamepad>/dpad/down");
        private readonly InputAction _previous = Button(
            "MapPrevious", "<Keyboard>/leftArrow", "<Keyboard>/upArrow", "<Gamepad>/dpad/left");
        private readonly InputAction _drag = Button("MapDrag", "<Mouse>/leftButton");

        private KeyRepeat _zoomInRepeat;
        private KeyRepeat _zoomOutRepeat;
        private KeyRepeat _nextRepeat;
        private KeyRepeat _previousRepeat;

        public bool IsMapOpen { get; private set; }

        public int ZoomSteps { get; private set; }

        public bool IsWholePressed => IsMapOpen && _whole.WasPressedThisFrame();

        public int LandmarkSteps { get; private set; }

        public bool IsDragHeld => IsMapOpen && _drag.IsPressed();

        /// <summary>The arrows belong to the map, not to the flight.</summary>
        public bool IsArrowHeld => IsMapOpen && (_next.IsPressed() || _previous.IsPressed());

        public void SetMapOpen(bool isOpen)
        {
            if (IsMapOpen == isOpen)
            {
                return;
            }
            IsMapOpen = isOpen;
            ZoomSteps = LandmarkSteps = 0;
            foreach (var action in new[] { _zoomIn, _zoomOut, _whole, _next, _previous, _drag })
            {
                if (isOpen)
                {
                    action.Enable();
                }
                else
                {
                    action.Disable();
                }
            }
        }

        /// <summary>Call once a frame.</summary>
        public void Sample(float time)
        {
            if (!IsMapOpen)
            {
                return;
            }
            ZoomSteps = Read(ref _zoomInRepeat, _zoomIn, time) - Read(ref _zoomOutRepeat, _zoomOut, time);
            LandmarkSteps = Read(ref _nextRepeat, _next, time) - Read(ref _previousRepeat, _previous, time);
        }

        public void Dispose()
        {
            _zoomIn.Dispose();
            _zoomOut.Dispose();
            _whole.Dispose();
            _next.Dispose();
            _previous.Dispose();
            _drag.Dispose();
        }

        private static int Read(ref KeyRepeat repeat, InputAction action, float time)
        {
            return repeat.Step(action.IsPressed(), time) ? 1 : 0;
        }

        private static InputAction Button(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths)
            {
                action.AddBinding(path);
            }
            return action;
        }
    }
}
