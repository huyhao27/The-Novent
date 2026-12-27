using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Visuals
{
    public sealed class SheetCharacterTests
    {
        private readonly CharacterSettings _settings = new();

        // Screen down is -x-z, screen right is +x-z.
        [TestCase(0f, -1f, 0)]
        [TestCase(1f, -1f, 1)]
        [TestCase(1f, 0f, 2)]
        [TestCase(1f, 1f, 3)]
        [TestCase(0f, 1f, 4)]
        [TestCase(-1f, 0f, 6)]
        [TestCase(-1f, -1f, 7)]
        [TestCase(-0.05f, -1f, 0)]
        public void ColumnOf_Direction_IsTheNearestOfEight(float x, float z, int expected)
        {
            Assert.That(SheetFrames.ColumnOf(new Vector2(x, z)), Is.EqualTo(expected));
        }

        [TestCase(CharacterPose.Idle, false, 0)]
        [TestCase(CharacterPose.Fly, false, 1)]
        [TestCase(CharacterPose.Dash, false, 2)]
        [TestCase(CharacterPose.Dash, true, 2)]
        [TestCase(CharacterPose.Stunned, true, 3)]
        [TestCase(CharacterPose.Fly, true, 4)]
        public void RowOf_SpaceSuit_FollowsPoseAndTool(CharacterPose pose, bool hasTool, int expected)
        {
            Assert.That(SheetFrames.RowOf(CharacterSuit.Space, pose, hasTool, 0f), Is.EqualTo(expected));
        }

        [TestCase(CharacterPose.Idle, 0.5f, 0)]
        [TestCase(CharacterPose.Walk, 0f, 1)]
        [TestCase(CharacterPose.Walk, 0.99f, 6)]
        [TestCase(CharacterPose.Jog, 0f, 7)]
        [TestCase(CharacterPose.Jog, 0.99f, 12)]
        public void RowOf_StationSuit_RunsThroughTheSteps(CharacterPose pose, float stride, int expected)
        {
            Assert.That(SheetFrames.RowOf(CharacterSuit.Station, pose, false, stride), Is.EqualTo(expected));
        }

        [Test]
        public void AreaOf_FirstRow_IsAtTheTopOfThePicture()
        {
            var grid = new SheetGrid(8, 5, Vector2.one, Vector2.zero);

            Assert.That(grid.AreaOf(new Rect(0f, 0f, 800f, 500f), 0, 0), Is.EqualTo(new Rect(0f, 400f, 100f, 100f)));
            Assert.That(grid.AreaOf(new Rect(0f, 0f, 800f, 500f), 7, 4), Is.EqualTo(new Rect(700f, 0f, 100f, 100f)));
        }

        [Test]
        public void ToolHold_AimingRight_FlipsThePictureAndPutsTheMuzzleRight()
        {
            var hold = new ToolHold(Vector2.zero, new Vector2(1f, -1f), "TOL-603", 1f, _settings);

            Assert.That(hold.IsFlipped, Is.True);
            Assert.That(hold.Tilt, Is.EqualTo(_settings.ToolDroop).Within(0.01f));
            Assert.That(Vector3.Dot(hold.Tip, new Vector3(1f, 0f, -1f).normalized), Is.GreaterThan(1.4f));
        }

        [TestCase(1f, -1f)]
        [TestCase(-1f, 1f)]
        public void ToolHold_HangingTool_PointsLowerThanALevelOne(float x, float z)
        {
            var aim = new Vector2(x, z);
            var up = new Vector3(0.5f, 0.7071f, 0.5f);

            var hanging = Vector3.Dot(new ToolHold(Vector2.zero, aim, "TOL-601", 0f, _settings).Tip, up);
            var level = Vector3.Dot(new ToolHold(Vector2.zero, aim, "TOL-601", 1f, _settings).Tip, up);

            Assert.That(hanging, Is.LessThan(level - 0.1f));
        }

        [TestCase("TOL-603", 1, null)]
        [TestCase("TOL-603", 2, "TOL-603_PlasmaRifle_Tier2_Held")]
        [TestCase("TOL-401", 2, null)]
        [TestCase(null, 2, null)]
        public void UpgradedOf_OnlyToolsWithASecondPicture_ChangeLook(string toolId, int level, string expected)
        {
            Assert.That(HeldToolArt.UpgradedOf(toolId, level), Is.EqualTo(expected));
        }

        [Test]
        public void StepCounter_OneDoubleStep_PutsTwoFeetDown()
        {
            var steps = new StepCounter();
            var feet = 0;
            for (var i = 0; i < 101; i++)
            {
                feet += steps.Step(1.4f, 1f, 0.01f) ? 1 : 0;
            }

            Assert.That(feet, Is.EqualTo(2));
            Assert.That(steps.Step(0.05f, 1f, 1f), Is.False);
        }
    }
}
