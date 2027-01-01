using System.Collections.Generic;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class LookTests
    {
        private static readonly Vector2 s_screenRight = new Vector2(1f, -1f).normalized;
        private static readonly Vector2 s_screenUp = new Vector2(1f, 1f).normalized;

        [Test]
        public void FacesRight_NearlyVertical_KeepsLastSide()
        {
            var facing = (s_screenUp + s_screenRight * 0.1f).normalized;

            Assert.That(CreatureLook.FacesRight(facing, false, 0.25f), Is.False);
            Assert.That(CreatureLook.FacesRight(facing, true, 0.25f), Is.True);
        }

        [Test]
        public void FacesRight_ClearSide_Follows()
        {
            Assert.That(CreatureLook.FacesRight(s_screenRight, false, 0.25f), Is.True);
            Assert.That(CreatureLook.FacesRight(-s_screenRight, true, 0.25f), Is.False);
        }

        [Test]
        public void HeadingTilt_ClimbingToEitherSide_LiftsTheHead()
        {
            var right = CreatureLook.HeadingTilt((s_screenRight + s_screenUp).normalized, true, 1f, 90f);
            var left = CreatureLook.HeadingTilt((s_screenUp - s_screenRight).normalized, false, 1f, 90f);

            Assert.That(right, Is.GreaterThan(0f));
            Assert.That(left, Is.EqualTo(-right).Within(0.01f));
        }

        [Test]
        public void HeadingTilt_StraightUp_StaysWithinMax()
        {
            Assert.That(CreatureLook.HeadingTilt(s_screenUp, true, 1f, 40f), Is.EqualTo(40f));
        }

        [TestCase(1, CreatureMood.Alert, false, false, true, "Phase1")]
        [TestCase(1, CreatureMood.Telegraphing, false, false, true, "Phase1_Attack")]
        [TestCase(2, CreatureMood.Calm, false, false, true, "Transition")]
        [TestCase(2, CreatureMood.Chasing, false, false, true, "Phase2")]
        [TestCase(2, CreatureMood.Attacking, false, false, true, "Phase2_Attack")]
        [TestCase(2, CreatureMood.Attacking, false, false, false, "Phase2_Attack_Left")]
        [TestCase(2, CreatureMood.Recovering, true, false, true, "Phase2_Open")]
        [TestCase(2, CreatureMood.Stasis, true, true, true, "Phase2_Stagger")]
        public void BodyState_EverySituation_HasItsPicture(
            int phase, CreatureMood mood, bool isOpen, bool isStunned, bool isRight, string expected)
        {
            Assert.That(BossLook.BodyState(phase, mood, isOpen, isStunned, isRight), Is.EqualTo(expected));
        }

        [TestCase(100f, VisualStates.Default)]
        [TestCase(50f, VisualStates.Cracked)]
        [TestCase(0f, VisualStates.Broken)]
        public void AnchorState_LosingHp_Breaks(float hp, string expected)
        {
            Assert.That(BossLook.AnchorState(hp, 100f), Is.EqualTo(expected));
        }

        [TestCase(FlyerState.Stunned, 5f, CharacterPose.Stunned)]
        [TestCase(FlyerState.Dashing, 5f, CharacterPose.Dash)]
        [TestCase(FlyerState.Flying, 5f, CharacterPose.Fly)]
        [TestCase(FlyerState.Flying, 1.1f, CharacterPose.Idle)]
        public void PoseOf_StrongerReason_Wins(FlyerState state, float speed, CharacterPose expected)
        {
            Assert.That(PlayerLook.PoseOf(state, speed), Is.EqualTo(expected));
        }

        [Test]
        public void PoseOf_OutOfOxy_BeatsEveryState()
        {
            Assert.That(PlayerLook.PoseOf(FlyerState.Stunned, 5f, true), Is.EqualTo(CharacterPose.Suffocating));
        }

        [Test]
        public void DashTrail_OneDash_LeavesTwoPictures()
        {
            var trail = new DashTrail();
            var pictures = 0;
            for (var i = 0; i < 20; i++)
            {
                pictures += trail.Step(true, 0.02f) ? 1 : 0;
            }

            Assert.That(pictures, Is.EqualTo(2));
            Assert.That(trail.Step(false, 0.02f), Is.False);
            Assert.That(trail.Step(true, 0.02f), Is.True);
        }

        [Test]
        public void IsShown_Vulnerable_NeverBlinks()
        {
            for (var time = 0f; time < 1f; time += 0.01f)
            {
                Assert.That(PlayerLook.IsShown(false, time), Is.True);
            }
        }

        [Test]
        public void DarknessAt_WalkingAway_GrowsToFullDarkness()
        {
            var night = new NightSettings();

            Assert.That(NightLook.DarknessAt(0f, night), Is.EqualTo(0f));
            Assert.That(NightLook.DarknessAt(night.LightReach, night), Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(NightLook.DarknessAt(4f, night), Is.InRange(0.01f, 0.54f));
        }

        [Test]
        public void Sites_Corridor_KeepOffTheDoorAndSinkIntoTheFloorBesideIt()
        {
            var door = new DoorNumbers { Position = new Vector2(1.62f, 34.56f), LampSpacing = 3f };

            var sites = BuoyLine.Sites(new Rect(-4f, 20f, 8f, 30f), door);

            Assert.That(sites, Has.None.Matches<GuideLamp>(lamp => Vector2.Distance(lamp.Position, door.Position) < 2.6f));
            Assert.That(sites, Has.Some.Matches<GuideLamp>(lamp => lamp.IsInFloor && lamp.Position.x > 0f));
            Assert.That(sites, Has.None.Matches<GuideLamp>(lamp => lamp.IsInFloor && lamp.Position.x < 0f));
        }

        [Test]
        public void AimSlide_PointerNearMiddle_IsZeroAndFullAtTheEdge()
        {
            var half = new Vector2(11f, 6.5f);

            Assert.That(AimSlide.Of(s_screenRight * 3f, s_screenRight * 3f, half, 16f, 4f), Is.EqualTo(Vector2.zero));
            Assert.That(AimSlide.Of(s_screenRight * 11f, s_screenRight * 11f, half, half.x + 2f, 4f).magnitude, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void AlphaOf_EndOfWarning_Blinks()
        {
            var combat = new CombatViewSettings();

            Assert.That(AttackPainter.AlphaOf(0.2f, 0f, combat), Is.EqualTo(combat.WarningAlpha));
            Assert.That(AttackPainter.AlphaOf(0.9f, 0f, combat), Is.EqualTo(1f));
            Assert.That(AttackPainter.AlphaOf(0.9f, 1f / combat.BlinkRate + 0.001f, combat), Is.EqualTo(combat.WarningAlpha));
        }
    }
}
