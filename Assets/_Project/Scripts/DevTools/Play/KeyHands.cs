using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Novent.DevTools.Play
{
    /// <summary>
    /// Turns what a play check wants to do into keys and a mouse, so that it goes through the game's own input:
    /// bindings, contexts, focus and all. Dispose gives the Editor its input settings back.
    /// </summary>
    public sealed class KeyHands : IDisposable
    {
        // A tapped key stays down and up for this many frames.
        private const int TapFrames = 4;
        private const float AimHeight = 0.55f;

        private readonly Keyboard _keyboard;
        private readonly Mouse _mouse;
        private readonly List<InputDevice> _realDevices;
        private readonly InputSettings.BackgroundBehavior _background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editor;
        private Vector2 _pointer;
        private float _owed;

        public KeyHands()
        {
            var settings = InputSystem.settings;
            _background = settings.backgroundBehavior;
            _editor = settings.editorInputBehaviorInPlayMode;
            // The Game view has no focus while tests run.
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // With these settings whatever somebody types anywhere on this computer would play along.
            _realDevices = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Pointer or Gamepad)).ToList();
            _realDevices.ForEach(device => InputSystem.DisableDevice(device));
            _keyboard = InputSystem.AddDevice<Keyboard>("Play Check Keyboard");
            _mouse = InputSystem.AddDevice<Mouse>("Play Check Mouse");
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
            _realDevices.ForEach(InputSystem.EnableDevice);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        }

        /// <summary>Call every frame.</summary>
        public void Apply(in PlayerCommand command)
        {
            var keys = new KeyboardState();
            Steer(command.Move, ref keys);
            // One key: it runs on foot and dashes outside.
            var isOnFoot = Services.TryGet<ITripMap>(out var map) && map.Current == null;
            keys.Set(Key.LeftShift, isOnFoot ? command.Move != Vector2.zero : command.DashPressed && IsTapDown());
            keys.Set(Key.E, command.InteractHeld && (!command.InteractPressed || IsHoldOffered() || IsTapDown()));
            if (command.Slot > 0)
            {
                keys.Set(Key.Digit1 + command.Slot - 1, IsTapDown());
            }
            InputSystem.QueueStateEvent(_keyboard, keys);
            if (command.IsAiming && Camera.main != null)
            {
                _pointer = Camera.main.WorldToScreenPoint(command.AimPoint.ToWorld(AimHeight));
            }
            Point(command.FireHeld || command.FirePressed);
        }

        /// <summary>Call every frame for TapFrames * 2 frames or until the button has done its work.</summary>
        public void Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, IsTapDown() ? new KeyboardState(key) : new KeyboardState());
        }

        public void Hold(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
        }

        public void Release()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Point(false);
        }

        public void PointAt(Button button, bool isDown)
        {
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            _pointer = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            Point(isDown);
        }

        private void Point(bool isDown)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = _pointer }.WithButton(MouseButton.Left, isDown));
        }

        // Eight directions, and a slower pace as a share of the frames.
        private void Steer(Vector2 move, ref KeyboardState keys)
        {
            _owed = Mathf.Min(_owed + move.magnitude, 1f);
            if (move == Vector2.zero || _owed < 1f)
            {
                return;
            }
            _owed -= 1f;
            const float slope = 0.38f;
            var way = move.normalized;
            var right = Vector2.Dot(way, IsoView.PlaneRight);
            var up = Vector2.Dot(way, IsoView.PlaneAway);
            keys.Set(Key.D, right > slope);
            keys.Set(Key.A, right < -slope);
            keys.Set(Key.W, up > slope);
            keys.Set(Key.S, up < -slope);
        }

        private static bool IsTapDown()
        {
            return Time.frameCount / TapFrames % 2 == 0;
        }

        private static bool IsHoldOffered()
        {
            var prompts = Services.Get<IInteractions>().Prompts;
            return prompts.Count > 0 && prompts[0].HoldSeconds > 0f;
        }
    }
}
