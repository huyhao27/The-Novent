using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Visuals
{
    public sealed class ModelPoseTests
    {
        [TestCase(CharacterSuit.Space, CharacterPose.Idle, null, false, "Float")]
        [TestCase(CharacterSuit.Space, CharacterPose.Fly, null, false, "Fly")]
        [TestCase(CharacterSuit.Space, CharacterPose.Stunned, "TOL-603", true, "Hit")]
        [TestCase(CharacterSuit.Space, CharacterPose.Dash, "TOL-603", false, "Dash")]
        [TestCase(CharacterSuit.Space, CharacterPose.Suffocating, "TOL-603", true, "Suffocate")]
        [TestCase(CharacterSuit.Space, CharacterPose.Fly, "TOL-603", false, "Hold_TOL-603")]
        [TestCase(CharacterSuit.Space, CharacterPose.Idle, "TOL-604", true, "Use_TOL-604")]
        [TestCase(CharacterSuit.Station, CharacterPose.Idle, "TOL-603", false, "Stand")]
        [TestCase(CharacterSuit.Station, CharacterPose.Walk, null, false, "Walk")]
        [TestCase(CharacterSuit.Station, CharacterPose.Jog, null, false, "Run")]
        public void ClipOf_State_NamesTheClip(CharacterSuit suit, CharacterPose pose, string tool, bool isInUse, string expected)
        {
            Assert.That(ModelPose.ClipOf(suit, pose, tool, isInUse), Is.EqualTo(expected));
        }

        [TestCase(0f, "Stand")]
        [TestCase(1.4f, "Walk")]
        [TestCase(2.3f, "Run")]
        public void ClipOf_StationSpeed_PlaysTheCorrespondingClip(float speed, string clip)
        {
            var pose = WalkerView.PoseAt(speed, (1.4f + 2.3f) * 0.5f);
            Assert.That(ModelPose.ClipOf(CharacterSuit.Station, pose, null, false), Is.EqualTo(clip));
        }

        // Yaw about +y: from +z to +x is +90.
        [TestCase(0f, 1f, 1f, 1f, 45f)]
        [TestCase(0f, 1f, -1f, 1f, -45f)]
        [TestCase(0f, 1f, 1f, -1f, ModelPose.MaxTwist)]
        public void TwistOf_FacingOffHips_IsClampedYaw(float hipX, float hipZ, float x, float z, float expected)
        {
            Assert.That(ModelPose.TwistOf(new Vector2(hipX, hipZ), new Vector2(x, z)), Is.EqualTo(expected).Within(0.01f));
        }
    }
}
