using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Input;
using Novent.Gameplay.Shared.Input;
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
            public float Scroll { get; set; }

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
            _input.Scroll = 0f;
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
        public void Sample_Yaw45_UpOnScreenIsPlusXPlusZ()
        {
            _input.Move = Vector2.up;
            _input.PointerPosition = new Vector2(3f, 4f);

            _commands.Sample(_input, new Camera45());
            _commands.Step(0.02f);

            var command = _commands.Current;
            Assert.That(command.Move.x, Is.EqualTo(0.7071f).Within(1e-3f));
            Assert.That(command.Move.y, Is.EqualTo(0.7071f).Within(1e-3f));
            Assert.That(command.IsAiming);
            Assert.That(command.AimPoint, Is.EqualTo(new Vector2(6f, 8f)));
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
            _commands.SetOverride(() => new PlayerCommand { BrakeHeld = true });

            var command = SampleAndStep();
            Assert.That(command.BrakeHeld);
            Assert.That(command.Move, Is.EqualTo(Vector2.zero));

            _commands.SetOverride(null);
            Assert.That(SampleAndStep().Move, Is.EqualTo(Vector2.up));
        }
    }
}
