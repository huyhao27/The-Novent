using System;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class WalkerTests
    {
        private const float Close = 0.001f;

        private FakeCommands _commands;
        private FakeInteractions _interactions;
        private Walker _walker;

        [SetUp]
        public void SetUp()
        {
            _commands = new FakeCommands();
            _interactions = new FakeInteractions();
            _walker = new Walker(new PlayerNumbers(), _interactions, () => new OfflineSession(1), _commands);
        }

        [Test]
        public void Step_DirectionHeld_WalksUntilRunIsHeld()
        {
            Enter(Vector2.zero);

            Walk(Vector2.one, 45);
            Assert.That(_walker.Velocity.magnitude, Is.EqualTo(1.4f).Within(Close));
            Assert.That(_walker.StepRate, Is.EqualTo(1.6f).Within(Close));

            Walk(Vector2.one, 100);
            Assert.That(_walker.Velocity.magnitude, Is.EqualTo(1.4f).Within(Close));

            Walk(Vector2.one, 40, isRunHeld: true);
            Assert.That(_walker.Velocity.magnitude, Is.EqualTo(2.3f).Within(Close));
            Assert.That(_walker.StepRate, Is.EqualTo(2f).Within(Close));
            Assert.That(_walker.Facing.x, Is.EqualTo(_walker.Facing.y).Within(Close));
        }

        [Test]
        public void Step_TurnsBackWhileRunning_KeepsRunningUntilReleased()
        {
            Enter(Vector2.zero);
            Walk(Vector2.right, 30, isRunHeld: true);

            Walk(Vector2.left, 25, isRunHeld: true);
            Assert.That(_walker.Velocity.x, Is.EqualTo(-2.3f).Within(Close));

            Walk(Vector2.left, 15);
            Assert.That(_walker.Velocity.x, Is.EqualTo(-1.4f).Within(Close));
        }

        [Test]
        public void Step_RunHeldAtRest_BlendsBeforeMovingAndFillsPartialStick()
        {
            var numbers = new PlayerNumbers();
            var gait = new WalkGait(numbers);
            gait.Step(Vector2.right * 0.5f, false, 0f, numbers.JogBlendSeconds);
            Assert.That(gait.Drive.x, Is.EqualTo(numbers.WalkSpeed * 0.5f).Within(Close));

            var halfBlend = numbers.JogBlendSeconds * 0.5f;
            gait.Step(Vector2.zero, true, 0f, halfBlend);
            Assert.That(gait.Drive, Is.EqualTo(Vector2.zero));
            gait.Step(Vector2.right * 0.5f, true, 0f, halfBlend);
            Assert.That(gait.Drive.x, Is.EqualTo(numbers.JogSpeed).Within(Close));

            gait.Step(Vector2.right, false, 0f, halfBlend);
            Assert.That(gait.Drive.x, Is.EqualTo((numbers.WalkSpeed + numbers.JogSpeed) * 0.5f).Within(Close));
        }

        [Test]
        public void Step_StartingAndStopping_UsesTableAccelerationAndDeceleration()
        {
            var numbers = new PlayerNumbers();
            var gait = new WalkGait(numbers);
            gait.Step(Vector2.right, false, 0f, PlayerRig.Step);
            Assert.That(gait.Drive.x, Is.EqualTo(numbers.WalkAcceleration * PlayerRig.Step).Within(Close));

            gait.Step(Vector2.right, false, 0f, 1f);
            gait.Step(Vector2.zero, false, 0f, PlayerRig.Step);
            Assert.That(gait.Drive.x, Is.EqualTo(numbers.WalkSpeed - numbers.WalkDeceleration * PlayerRig.Step).Within(Close));
        }

        [Test]
        public void Step_KeysReleased_StopsWithinAnEighthOfASecondAndKeepsFacing()
        {
            Enter(Vector2.zero);
            Walk(Vector2.left, 30);
            var position = _walker.Position;

            Walk(Vector2.zero, 7);

            Assert.That(_walker.Velocity, Is.EqualTo(Vector2.zero));
            Assert.That(Vector2.Distance(_walker.Position, position), Is.InRange(0.001f, 0.1f));
            Assert.That(Vector2.Distance(_walker.Facing, Vector2.left), Is.LessThan(Close));
        }

        [Test]
        public void Step_NewDirection_TurnsTheBodyAtTheTableSpeed()
        {
            Enter(Vector2.zero);

            Walk(Vector2.right, 5);

            // 540 degrees per second for a tenth of a second.
            Assert.That(Vector2.Angle(Vector2.up, _walker.Facing), Is.EqualTo(54f).Within(0.1f));
        }

        [Test]
        public void Step_InThePort_RunsAtOnceAndSlowerWithACrate()
        {
            Enter(Vector2.zero, WalkPace.Port);
            Walk(Vector2.right, 30);
            Assert.That(_walker.Velocity.x, Is.EqualTo(4.75f).Within(Close));

            _walker.IsCarrying = true;
            Walk(Vector2.right, 30);

            Assert.That(_walker.Velocity.x, Is.EqualTo(4.75f * 0.85f).Within(Close));
        }

        [Test]
        public void Step_DiagonallyIntoACounter_SlidesAlongIt()
        {
            Enter(Vector2.zero, WalkPace.Port,
                MapSolid.Box("counter", "Counter", new Vector2(2f, 0f), new Vector2(1f, 20f), 0f, 1f));

            Walk(Vector2.one, 50);

            Assert.That(_walker.Position.x, Is.EqualTo(1.1f).Within(0.01f));
            Assert.That(_walker.Velocity.x, Is.EqualTo(0f).Within(0.02f));
            Assert.That(_walker.Velocity.y, Is.EqualTo(4.75f / Mathf.Sqrt(2f)).Within(0.02f));
        }

        [Test]
        public void Step_ClippingACorner_RoundsIt()
        {
            Enter(new Vector2(0f, 0.7f), WalkPace.Port,
                MapSolid.Box("crate", "Crate", new Vector2(3f, 0f), Vector2.one, 0f, 1f));

            Walk(Vector2.right, 60);

            Assert.That(_walker.Position.x, Is.GreaterThan(4.5f));
        }

        // A notch: pushing straight into the end of a wall that reaches just past the walker's middle.
        [Test]
        public void Step_PushingIntoTheEndOfAWall_GoesRoundIt()
        {
            Enter(new Vector2(0f, 0.1f), WalkPace.Station,
                MapSolid.Box("wall", "Wall", new Vector2(2f, -1f), new Vector2(0.5f, 3f), 0f, 1f));

            Walk(Vector2.right, 150);

            Assert.That(_walker.Position.x, Is.GreaterThan(2.7f));
        }

        [Test]
        public void Step_PushingIntoAWideWall_StaysThere()
        {
            Enter(Vector2.zero, WalkPace.Station,
                MapSolid.Box("wall", "Wall", new Vector2(2f, 0f), new Vector2(0.5f, 20f), 0f, 1f));

            Walk(Vector2.right, 150);

            Assert.That(_walker.Position.x, Is.EqualTo(1.35f).Within(0.02f));
            Assert.That(_walker.Position.y, Is.EqualTo(0f).Within(0.02f));
        }

        [Test]
        public void IsMovementEnabled_False_FreezesAndBlocksInteraction()
        {
            Enter(Vector2.zero);

            _walker.IsMovementEnabled = false;
            Walk(Vector2.right, 10);

            Assert.That(_walker.Position, Is.EqualTo(Vector2.zero));
            Assert.That(_walker.CanInteract, Is.False);
        }

        [Test]
        public void EnterAndLeave_TakeAndGiveBackTheInteractions()
        {
            Enter(Vector2.zero);
            Assert.That(_walker.IsActive, Is.True);
            Assert.That(_interactions.Actor, Is.SameAs(_walker));

            _walker.Leave();

            Assert.That(_walker.IsActive, Is.False);
            Assert.That(_walker.CanInteract, Is.False);
            Assert.That(_interactions.Actor, Is.Null);
        }

        private void Enter(Vector2 position, WalkPace pace = WalkPace.Station, params MapSolid[] solids)
        {
            _walker.Enter(PlayerRig.Space(solids ?? Array.Empty<MapSolid>()), position, Vector2.up, pace);
        }

        private void Walk(Vector2 move, int steps, bool isRunHeld = false)
        {
            _commands.Current = new PlayerCommand { Move = move, RunHeld = isRunHeld };
            for (var i = 0; i < steps; i++)
            {
                _walker.Step(PlayerRig.Step);
            }
        }
    }
}
