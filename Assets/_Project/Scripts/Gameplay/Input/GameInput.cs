using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Keeps exactly one action map of the game's actions asset enabled: the map named after the live
    /// context. Panels stack on top of the base context with a counter, so closing one of two open
    /// panels stays in UI and closing the last returns to whatever the base context is by then.
    /// </summary>
    public sealed class GameInput : IGameInput, IDisposable
    {
        private const string MoveAction = "Move";
        private const string PointAction = "Point";
        private const string ScrollAction = "ScrollWheel";
        private const float FilmRepeatDelay = 0.4f;
        private const float FilmRepeatInterval = 0.12f;
        private const float FilmStickThreshold = 0.6f;

        // Enum.ToString allocates, and commands are read every frame.
        private static readonly string[] s_commandNames = Enum.GetNames(typeof(InputCommand));

        private readonly InputActionAsset _actions;
        private readonly DigitKeys _digits = new();
        private readonly Dictionary<ButtonControl, double> _filmRepeatAt = new();
        private InputContext _baseContext;
        private int _uiDepth;
        private InputActionMap _liveMap;
        private InputAction _aimStick;
        private InputAction _aimPointerDelta;
        private InputAction _aimPointerClick;

        public GameInput(InputActionAsset actions, InputContext baseContext)
        {
            _actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            foreach (var context in (InputContext[])Enum.GetValues(typeof(InputContext)))
            {
                _actions.FindActionMap(context.ToString(), throwIfNotFound: true);
            }
            _actions.Disable();
            _baseContext = baseContext;
            EnableMap(Context);
        }

        public InputContext Context => _uiDepth > 0 ? InputContext.UI : _baseContext;

        public Vector2 Move => ReadVector(MoveAction);

        public Vector2 PointerPosition => ReadVector(PointAction);

        // The binding selects the device; the web threshold applies to the raw axes.
        public Vector2 AimStick => _aimStick?.activeControl is StickControl stick
            ? stick.ReadUnprocessedValue() : Vector2.zero;

        public bool DidUseAimPointer => (_aimPointerDelta != null && _aimPointerDelta.ReadValue<Vector2>() != Vector2.zero)
            || (_aimPointerClick != null && _aimPointerClick.WasPressedThisFrame());

        public int DigitPressed => _digits.Pressed;

        public float Scroll => ReadVector(ScrollAction).y;

        public void SetBaseContext(InputContext context)
        {
            ChangeContext(() => _baseContext = context);
        }

        public void PushUI()
        {
            ChangeContext(() => _uiDepth++);
        }

        public bool PopUI()
        {
            if (_uiDepth == 0)
            {
                return false;
            }
            ChangeContext(() => _uiDepth--);
            return true;
        }

        public bool IsHeld(InputCommand command)
        {
            var action = FindLive(command);
            return action != null && action.IsPressed();
        }

        public bool WasPressed(InputCommand command)
        {
            var action = FindLive(command);
            if (command == InputCommand.FilmAdvance && action != null)
            {
                return FilmKeyPressed(action);
            }
            return action != null && action.WasPressedThisFrame();
        }

        // Check every bound key's edge so holding one key cannot swallow the next tap.
        private bool FilmKeyPressed(InputAction action)
        {
            var isPressed = false;
            var now = Time.unscaledTimeAsDouble;
            foreach (var control in action.controls)
            {
                if (control.device is Keyboard keyboard)
                {
                    isPressed |= FilmKeyPressed(keyboard);
                }
                else if (control.device is Gamepad pad && control is ButtonControl button)
                {
                    var isStick = button.parent == pad.leftStick;
                    var canRepeat = isStick || button.parent == pad.dpad
                        || button == pad.leftTrigger || button == pad.rightTrigger;
                    isPressed |= canRepeat
                        ? ReadFilmRepeat(button, isStick ? FilmStickThreshold : InputSystem.settings.defaultButtonPressPoint, now)
                        : button.wasPressedThisFrame;
                }
            }
            return isPressed;
        }

        // The binding only selects the keyboard: a wildcard over its keys does not resolve.
        private static bool FilmKeyPressed(Keyboard keyboard)
        {
            if (keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed || keyboard.leftMetaKey.isPressed
                || keyboard.rightMetaKey.isPressed)
            {
                return false;
            }
            foreach (var key in keyboard.allKeys)
            {
                if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape && key.keyCode != Key.Tab
                    && (key.keyCode < Key.F1 || key.keyCode > Key.F12))
                {
                    return true;
                }
            }
            return false;
        }

        private bool ReadFilmRepeat(ButtonControl button, float threshold, double now)
        {
            if (button.ReadValue() <= threshold)
            {
                _filmRepeatAt.Remove(button);
                return false;
            }
            if (!_filmRepeatAt.TryGetValue(button, out var next))
            {
                _filmRepeatAt.Add(button, now + FilmRepeatDelay);
                return true;
            }
            if (now < next)
            {
                return false;
            }
            _filmRepeatAt[button] = now + FilmRepeatInterval;
            return true;
        }

        public void Dispose()
        {
            _actions.Disable();
            _digits.Dispose();
            _liveMap = null;
        }

        private void ChangeContext(Action change)
        {
            var previous = Context;
            change();
            if (Context == previous)
            {
                return;
            }
            EnableMap(Context);
            EventBus<InputContextChangedEvent>.Publish(new InputContextChangedEvent(previous, Context));
        }

        private void EnableMap(InputContext context)
        {
            _filmRepeatAt.Clear();
            _liveMap?.Disable();
            _liveMap = _actions.FindActionMap(context.ToString(), throwIfNotFound: true);
            _aimStick = _liveMap.FindAction("AimStick");
            _aimPointerDelta = _liveMap.FindAction("AimPointerDelta");
            _aimPointerClick = _liveMap.FindAction("AimPointerClick");
            _liveMap.Enable();
            _digits.SetEnabled(context == InputContext.Walk);
        }

        private InputAction FindLive(InputCommand command)
        {
            return _liveMap?.FindAction(s_commandNames[(int)command]);
        }

        private Vector2 ReadVector(string name)
        {
            var action = _liveMap?.FindAction(name);
            return action != null ? action.ReadValue<Vector2>() : Vector2.zero;
        }
    }
}
