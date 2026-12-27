using System;
using UnityEngine.InputSystem;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// The number keys 1–6 on foot, where they choose from a list. Apart from the Slot actions of the
    /// input asset, which pick tools and exist only out in space.
    /// </summary>
    public sealed class DigitKeys : IDisposable
    {
        public const int Count = 6;

        private readonly InputAction[] _keys = new InputAction[Count];

        public DigitKeys()
        {
            for (var i = 0; i < Count; i++)
            {
                _keys[i] = new InputAction("Digit" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
                _keys[i].AddBinding("<Keyboard>/numpad" + (i + 1));
            }
        }

        /// <summary>1–6 for the key that went down this frame, else 0.</summary>
        public int Pressed
        {
            get
            {
                for (var i = 0; i < Count; i++)
                {
                    if (_keys[i].WasPressedThisFrame())
                    {
                        return i + 1;
                    }
                }
                return 0;
            }
        }

        public void SetEnabled(bool isEnabled)
        {
            foreach (var key in _keys)
            {
                if (isEnabled)
                {
                    key.Enable();
                }
                else
                {
                    key.Disable();
                }
            }
        }

        public void Dispose()
        {
            foreach (var key in _keys)
            {
                key.Dispose();
            }
        }
    }
}
