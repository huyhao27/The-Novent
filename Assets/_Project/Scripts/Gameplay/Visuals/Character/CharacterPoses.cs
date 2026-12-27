using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The procedural animation: joint angles of a pose at a time.</summary>
    public static class CharacterPoses
    {
        private const float IdleRate = 2f;
        private const float StunRate = 14f;

        /// <param name="stride">Phase of the walk in double steps; one whole number = both legs once.</param>
        public static CharacterJoints Evaluate(CharacterPose pose, float time, float stride = 0f)
        {
            var breathe = Mathf.Sin(time * IdleRate);
            var joints = new CharacterJoints { ArmSpread = 18f, Bob = breathe * 0.015f };
            switch (pose)
            {
                case CharacterPose.Fly:
                    joints.Lean = 28f;
                    joints.LeftArm = joints.RightArm = -30f;
                    joints.LeftLeg = -25f;
                    joints.RightLeg = -12f;
                    break;
                case CharacterPose.Dash:
                    joints.Lean = 55f;
                    joints.LeftArm = joints.RightArm = -70f;
                    joints.LeftLeg = joints.RightLeg = -40f;
                    joints.Bob = 0f;
                    break;
                case CharacterPose.Stunned:
                    var shake = Mathf.Sin(time * StunRate);
                    joints.Lean = -15f;
                    joints.Tilt = shake * 12f;
                    joints.ArmSpread = 70f;
                    joints.LeftLeg = shake * 20f;
                    joints.RightLeg = -shake * 20f;
                    break;
                case CharacterPose.Walk:
                case CharacterPose.Jog:
                    var swing = Mathf.Sin(stride * 2f * Mathf.PI);
                    joints.ArmSpread = 8f;
                    joints.LeftLeg = swing * 35f;
                    joints.RightLeg = -swing * 35f;
                    joints.LeftArm = -swing * 28f;
                    joints.RightArm = swing * 28f;
                    joints.Bob = Mathf.Abs(swing) * 0.03f;
                    break;
                case CharacterPose.Aim:
                    joints.Lean = 6f;
                    joints.RightArm = 90f;
                    joints.LeftArm = 40f;
                    joints.ArmSpread = 6f;
                    break;
                default:
                    joints.LeftArm = joints.RightArm = breathe * 4f;
                    break;
            }
            return joints;
        }
    }
}
