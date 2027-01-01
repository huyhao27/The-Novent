using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Input;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using UnityEngine;

namespace Novent.Tests.Gameplay.Input
{
    public class PlayerCommandsTests
    {
        private sealed class FakeInput : IGameInput
        {
            public readonly HashSet<InputCommand> Held = new();
            public readonly HashSet<InputCommand> Pressed = new();

            public InputContext Context { get; set; } = InputContext.Flight;
            public Vector2 Move { get; set; }
            public Vector2 PointerPosition { get; set; }
            public Vector2 AimStick { get; set; }
            public bool DidUseAimPointer { get; set; }
            public float Scroll { get; set; }
            public int DigitPressed { get; set; }
            public bool IsCameraFilmBlocking { get; set; }

            public void SetBaseContext(InputContext context) => Context = context;
            public void PushUI() => Context = InputContext.UI;
            public bool PopUI() => false;
            public bool IsHeld(InputCommand command) => Held.Contains(command);
            public bool WasPressed(InputCommand command) => Pressed.Contains(command);
        }

        private sealed class Camera45 : IAimProjector
        {
            public float YawDegrees => 45f;

            public bool TryGetPointerOnPlane(Vector2 screenPoint, out Vector2 planePoint)
            {
                planePoint = screenPoint * 2f;
                return true;
            }
        }

        private readonly FakeInput _input = new();
        private PlayerCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _commands = new PlayerCommands();
            _input.Held.Clear();
            _input.Pressed.Clear();
            _input.Context = InputContext.Flight;
            _input.Move = Vector2.zero;
            _input.AimStick = Vector2.zero;
            _input.DidUseAimPointer = false;
            _input.Scroll = 0f;
            _input.DigitPressed = 0;
            _input.IsCameraFilmBlocking = false;
        }

        [Test]
        public void Step_FilmStartsAfterSampling_DropsQueuedMovementAndButtons()
        {
            _input.Move = Vector2.up;
            _input.Pressed.Add(InputCommand.Dash);
            _input.Pressed.Add(InputCommand.Attack);
            _input.Held.Add(InputCommand.Attack);
            _commands.Sample(_input, null);

            _input.IsCameraFilmBlocking = true;
            _commands.Step(0.02f);
            Assert.That(_commands.Current.Move, Is.EqualTo(Vector2.zero));
            Assert.That(_commands.Current.DashPressed || _commands.Current.FirePressed || _commands.Current.FireHeld, Is.False);
            Assert.That(_commands.Current.IsInputReset, Is.True);

            _input.Pressed.Clear();
            _input.Move = Vector2.zero;
            _input.IsCameraFilmBlocking = false;
            Assert.That(SampleAndStep().FireHeld, Is.False);

            _input.Pressed.Add(InputCommand.Attack);
            Assert.That(SampleAndStep().FireHeld, Is.True);
        }

        [Test]
        public void Step_NoSimulationDuringFilm_FirstResumedStepClearsDashAndHeldAttack()
        {
            _input.Pressed.Add(InputCommand.Dash);
            _input.Held.Add(InputCommand.Attack);
            _commands.Sample(_input, null);

            // No Step while the world is paused. Input can already have unblocked when it resumes.
            _input.Pressed.Clear();
            _commands.ResetAfterCameraFilm();
            var first = SampleAndStep();
            Assert.That(first.IsInputReset, Is.True);
            Assert.That(first.DashPressed, Is.False);
            Assert.That(first.FireHeld, Is.False);

            var second = SampleAndStep();
            Assert.That(second.IsInputReset, Is.False);
            Assert.That(second.DashPressed, Is.False);
            Assert.That(second.FireHeld, Is.False);
        }

        private PlayerCommand SampleAndStep()
        {
            _commands.Sample(_input, null);
            _commands.Step(0.02f);
            return _commands.Current;
        }

        [Test]
        public void Step_PressBetweenSteps_DeliveredExactlyOnce()
        {
            _input.Pressed.Add(InputCommand.Dash);
            _input.Pressed.Add(InputCommand.Slot3);
            _commands.Sample(_input, null);
            _input.Pressed.Clear();
            _commands.Sample(_input, null);

            _commands.Step(0.02f);
            Assert.That(_commands.Current.DashPressed);
            Assert.That(_commands.Current.Slot, Is.EqualTo(3));

            _commands.Step(0.02f);
            Assert.That(_commands.Current.DashPressed, Is.False);
            Assert.That(_commands.Current.Slot, Is.Zero);
        }

        [Test]
        public void Sample_Run_FollowsHoldOnlyInWalk()
        {
            _input.Held.Add(InputCommand.Run);
            Assert.That(SampleAndStep().RunHeld, Is.False);

            _input.Context = InputContext.Walk;
            Assert.That(SampleAndStep().RunHeld, Is.True);
            _commands.Step(0.02f);
            Assert.That(_commands.Current.RunHeld, Is.True);

            _input.Context = InputContext.UI;
            Assert.That(SampleAndStep().RunHeld, Is.False);
            _input.Context = InputContext.Walk;
            _input.Held.Clear();
            Assert.That(SampleAndStep().RunHeld, Is.False);
        }

        [Test]
        public void Step_DigitBetweenSteps_DeliveredExactlyOnce()
        {
            _input.Context = InputContext.Walk;
            _input.DigitPressed = 5;
            _commands.Sample(_input, null);
            _input.DigitPressed = 0;
            _commands.Sample(_input, null);

            _commands.Step(0.02f);
            Assert.That(_commands.Current.Digit, Is.EqualTo(5));

            _commands.Step(0.02f);
            Assert.That(_commands.Current.Digit, Is.Zero);
        }

        [Test]
        public void Sample_MapOpen_KeepsWheelAndClickButStillFlies()
        {
            _input.Move = Vector2.up;
            _input.Scroll = 1f;
            _input.Held.Add(InputCommand.Attack);
            _input.Pressed.Add(InputCommand.Attack);

            _commands.Sample(_input, null, true);
            _commands.Step(0.02f);
            Assert.That(_commands.Current.SlotStep, Is.Zero);
            Assert.That(_commands.Current.FireHeld || _commands.Current.FirePressed, Is.False);
            Assert.That(_commands.Current.Move, Is.EqualTo(Vector2.up));

            _commands.Sample(_input, null, true, true);
            _commands.Step(0.02f);
            Assert.That(_commands.Current.Move, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Sample_Yaw45_UpOnScreenIsPlusXPlusZ()
        {
            _input.Move = Vector2.up;
            _input.PointerPosition = new Vector2(3f, 4f);
            _input.DidUseAimPointer = true;

            _commands.Sample(_input, new Camera45());
            _commands.Step(0.02f);

            var command = _commands.Current;
            Assert.That(command.Move.x, Is.EqualTo(0.7071f).Within(1e-3f));
            Assert.That(command.Move.y, Is.EqualTo(0.7071f).Within(1e-3f));
            Assert.That(command.IsAiming);
            Assert.That(command.AimPoint, Is.EqualTo(new Vector2(6f, 8f)));
        }

        [TestCase(0.34f, false)]
        [TestCase(0.35f, false)]
        [TestCase(0.36f, true)]
        public void Sample_RightStick_UsesStrictRadialThreshold(float strength, bool isAiming)
        {
            _input.AimStick = new Vector2(strength, 0f);
            Assert.That(SampleAim().IsAiming, Is.EqualTo(isAiming));
        }

        [TestCase(1f, 0f, 1f, -1f)]
        [TestCase(0f, 1f, 1f, 1f)]
        public void Sample_RightStick_TurnsScreenAxesAndPlacesPointEightUnitsFromPlayer(
            float screenX, float screenY, float worldX, float worldZ)
        {
            var origin = new Vector2(10f, -4f);
            _input.AimStick = new Vector2(screenX, screenY);
            var command = SampleAim(origin);
            var expected = new Vector2(worldX, worldZ).normalized * 8f;
            Assert.That(command.IsAiming, Is.True);
            Assert.That(Vector2.Distance(command.AimPoint, origin + expected), Is.LessThan(1e-5f));
            Assert.That(command.StickAimOffset.magnitude, Is.EqualTo(8f).Within(1e-5f));
        }

        [Test]
        public void Sample_MouseAndStick_ReleaseDoesNotReturnToStalePointer()
        {
            _input.PointerPosition = new Vector2(3f, 4f);
            _input.DidUseAimPointer = true;
            Assert.That(SampleAim().AimPoint, Is.EqualTo(new Vector2(6f, 8f)));

            _input.DidUseAimPointer = false;
            _input.AimStick = Vector2.right;
            Assert.That(SampleAim().IsStickAimSource, Is.True);
            _input.AimStick = Vector2.zero;
            var released = SampleAim();
            Assert.That(released.IsAiming, Is.False);
            Assert.That(released.IsStickAimSource, Is.True);

            _input.DidUseAimPointer = true;
            Assert.That(SampleAim().AimPoint, Is.EqualTo(new Vector2(6f, 8f)));
            _input.DidUseAimPointer = false;
            Assert.That(SampleAim().IsAiming, Is.True);
            _input.AimStick = Vector2.up;
            Assert.That(SampleAim().IsStickAimSource, Is.True);
        }

        private PlayerCommand SampleAim(Vector2 origin = default)
        {
            _commands.Sample(_input, new Camera45(), playerPosition: origin);
            _commands.Step(0.02f);
            return _commands.Current;
        }

        [Test]
        public void Sample_UIHasInput_CommandIsNeutral()
        {
            _input.Move = Vector2.up;
            _input.Pressed.Add(InputCommand.Attack);
            _commands.Sample(_input, null);
            _input.Context = InputContext.UI;

            var command = SampleAndStep();

            Assert.That(command.Move, Is.EqualTo(Vector2.zero));
            Assert.That(command.FirePressed, Is.False);
        }

        [Test]
        public void Sample_KeyStillDownAfterPanelCloses_IgnoredUntilReleased()
        {
            _input.Context = InputContext.UI;
            SampleAndStep();
            _input.Context = InputContext.Flight;
            _input.Held.Add(InputCommand.Interact);

            Assert.That(SampleAndStep().InteractHeld, Is.False);

            _input.Held.Clear();
            SampleAndStep();
            _input.Held.Add(InputCommand.Interact);
            Assert.That(SampleAndStep().InteractHeld);
        }

        [Test]
        public void Step_HoldByHand_PassesTheKeysThroughUnchanged()
        {
            _commands = new PlayerCommands(() => new HoldFacts(false, null, true, false));
            Press(InputCommand.Interact);

            Assert.That(SampleAndStep().InteractHeld, Is.True);
            Release();
            Assert.That(SampleAndStep().InteractHeld, Is.False);
        }

        [Test]
        public void Step_TapToHold_OnePressKeepsTheKeyUntilItsWorkEnds()
        {
            InteractionButton? running = null;
            _commands = new PlayerCommands(() => new HoldFacts(true, running, false, false));
            Press(InputCommand.Recall);
            Assert.That(SampleAndStep().RecallHeld, Is.True);
            Release();

            running = InteractionButton.Recall;
            for (var i = 0; i < 100; i++)
            {
                Assert.That(SampleAndStep().RecallHeld, Is.True, i.ToString());
            }
            running = null;

            Assert.That(SampleAndStep().RecallHeld, Is.False);
        }

        [Test]
        public void Step_TapShorterThanAStep_StillCounts()
        {
            _commands = new PlayerCommands(() => new HoldFacts(true, null, false, false));
            Press(InputCommand.Bottle);
            _commands.Sample(_input, null);
            Release();

            Assert.That(SampleAndStep().BottleHeld, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Step_TapToHold_OnlyHoldsTheTriggerOfAToolThatNeedsIt(bool doesToolHold)
        {
            _commands = new PlayerCommands(() => new HoldFacts(true, null, doesToolHold, false));
            Press(InputCommand.Attack);
            Assert.That(SampleAndStep().FirePressed, Is.True);
            Release();

            Assert.That(SampleAndStep().FireHeld, Is.EqualTo(doesToolHold));
        }

        [Test]
        public void Step_PanelOpened_LetsGoOfATappedKey()
        {
            _commands = new PlayerCommands(() => new HoldFacts(true, InteractionButton.Share, false, false));
            Press(InputCommand.ShareOxygen);
            Assert.That(SampleAndStep().ShareHeld, Is.True);
            Release();
            _input.Context = InputContext.UI;
            SampleAndStep();
            _input.Context = InputContext.Flight;

            Assert.That(SampleAndStep().ShareHeld, Is.False);
        }

        [Test]
        public void Step_BotInTapToHold_CommandIsNotTouched()
        {
            _commands = new PlayerCommands(() => new HoldFacts(true, null, true, false));
            _commands.SetOverride(() => new PlayerCommand { InteractHeld = true, FireHeld = true });

            for (var i = 0; i < 50; i++)
            {
                Assert.That(SampleAndStep().InteractHeld && _commands.Current.FireHeld, Is.True);
            }
        }

        private void Press(InputCommand command)
        {
            _input.Held.Add(command);
            _input.Pressed.Add(command);
        }

        private void Release()
        {
            _input.Held.Clear();
            _input.Pressed.Clear();
        }

        [TestCase(-120f, 1)]
        [TestCase(120f, -1)]
        public void Sample_Wheel_StepsTheSlot(float scroll, int step)
        {
            _input.Scroll = scroll;

            Assert.That(SampleAndStep().SlotStep, Is.EqualTo(step));
        }

        [Test]
        public void SetOverride_BotCommand_ReplacesInputUntilCleared()
        {
            _input.Move = Vector2.up;
            _commands.SetOverride(() => new PlayerCommand { FireHeld = true });

            var command = SampleAndStep();
            Assert.That(command.FireHeld);
            Assert.That(command.Move, Is.EqualTo(Vector2.zero));

            _commands.SetOverride(null);
            Assert.That(SampleAndStep().Move, Is.EqualTo(Vector2.up));
        }
    }
}
