using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How a flyer holds itself.</summary>
    public static class PlayerLook
    {
        /// <summary>Slower than this a flyer hangs upright, u/s.</summary>
        public const float FlySpeed = 1.2f;

        /// <summary>A flyer that cannot be hurt, for players who do not want things to blink.</summary>
        public const float SafeAlpha = 0.45f;

        private const float BlinkRate = 16f;

        public static CharacterPose PoseOf(FlyerState state, float speed)
        {
            return state switch
            {
                FlyerState.Stunned => CharacterPose.Stunned,
                FlyerState.Dashing => CharacterPose.Dash,
                _ => speed > FlySpeed ? CharacterPose.Fly : CharacterPose.Idle
            };
        }

        /// <summary>A flyer that cannot be hurt blinks.</summary>
        public static bool IsShown(bool isInvulnerable, float time)
        {
            return !isInvulnerable || Mathf.FloorToInt(time * BlinkRate) % 2 != 0;
        }
    }
}
