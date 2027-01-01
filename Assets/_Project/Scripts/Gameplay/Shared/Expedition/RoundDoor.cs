using UnityEngine;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>
    /// How the round door answers one player (web 164, cua-tron.mjs): it opens as they come near and
    /// takes them when they stay slowly over it.
    /// </summary>
    public sealed class RoundDoor
    {
        private bool _wantsOpen;
        private bool _isArmed;
        private float _held;

        public RoundDoor(DoorNumbers numbers)
        {
            Numbers = numbers;
        }

        public DoorNumbers Numbers { get; }

        /// <summary>How far the leaves are open, 0–1.</summary>
        public float Open { get; private set; }

        /// <summary>Whether they have been far enough for the door to take them.</summary>
        public bool IsArmed => _isArmed;

        public bool WantsOpen => _wantsOpen;

        /// <summary>Holds the leaves shut; they open from there once let go.</summary>
        public void Shut()
        {
            Open = 0f;
        }

        public void Reset()
        {
            _wantsOpen = false;
            _isArmed = false;
            _held = 0f;
            Open = 0f;
        }

        /// <returns>True in the one step the door takes the player.</returns>
        public bool Step(Vector2 player, float speed, float deltaTime)
        {
            var far = Vector2.Distance(player, Numbers.Position);
            if (far <= Numbers.OpenRange)
            {
                _wantsOpen = true;
            }
            else if (far > Numbers.CloseRange)
            {
                _wantsOpen = false;
            }
            Open = Mathf.MoveTowards(Open, _wantsOpen ? 1f : 0f, deltaTime / Numbers.OpenSeconds);
            _isArmed |= far > Numbers.RearmRange;
            var isStaying = _isArmed && far <= Numbers.EnterRadius && speed <= Numbers.EnterMaxSpeed;
            _held = isStaying ? _held + deltaTime : 0f;
            if (_held <= Numbers.EnterHold)
            {
                return false;
            }
            _isArmed = false;
            _held = 0f;
            return true;
        }
    }
}
