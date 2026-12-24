using System.Collections.Generic;

namespace Novent.UI.Hud
{
    /// <summary>
    /// The value a HUD part shows now. HUDs read cheap getters every frame and build a string only
    /// when Changes says so.
    /// </summary>
    public struct Shown<T>
    {
        private T _value;
        private bool _hasValue;

        public T Value => _value;

        /// <summary>Stores the value; true when it differs from the one shown before.</summary>
        public bool Changes(T value)
        {
            if (_hasValue && EqualityComparer<T>.Default.Equals(_value, value))
            {
                return false;
            }
            _value = value;
            _hasValue = true;
            return true;
        }

        public void Forget()
        {
            _hasValue = false;
        }
    }
}
