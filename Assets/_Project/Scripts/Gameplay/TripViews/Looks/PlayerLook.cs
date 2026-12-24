using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How a flyer holds itself.</summary>
    public static class PlayerLook
    {
        private const float BlinkRate = 16f;

        public static CharacterPose PoseOf(FlyerState state, float speed, bool isUsingTool, float idleSpeed)
        {
            return state switch
            {
                FlyerState.Stunned => CharacterPose.Stunned,
                FlyerState.Dashing => CharacterPose.Dash,
                _ when isUsingTool => CharacterPose.Aim,
                _ => speed > idleSpeed ? CharacterPose.Fly : CharacterPose.Idle
            };
        }

        /// <summary>A flyer that cannot be hurt blinks.</summary>
        public static bool IsShown(bool isInvulnerable, float time)
        {
            return !isInvulnerable || Mathf.FloorToInt(time * BlinkRate) % 2 != 0;
        }
    }
}
