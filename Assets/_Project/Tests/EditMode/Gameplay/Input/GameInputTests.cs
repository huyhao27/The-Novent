using System;
using System.Linq;
using NUnit.Framework;
using Novent.Core.Events;
using Novent.Gameplay.Input;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Novent.Tests.Gameplay.Input
{
    // Pressing keys is not simulated: outside Play mode InputSystem.Update() runs an editor update,
    // which never drives actions, and InputTestFixture needs the package listed as testable. A disabled
    // action receives no input, so asserting which map is enabled pins the rule.
    public class GameInputTests
    {
        private const string ActionsPath = "Assets/_Project/Input/NoventInput.inputactions";

        private InputActionAsset _actions;
        private GameInput _input;

        [SetUp]
        public void SetUp()
        {
            // A copy, so enabling maps here never touches the asset the Editor has loaded.
            _actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath));
        }

        [TearDown]
        public void TearDown()
        {
            _input?.Dispose();
            Object.DestroyImmediate(_actions);
            EventBus<InputContextChangedEvent>.Clear();
        }

        [Test]
        public void PushUI_FromFlight_FlightActionsDisabledAndMoveZero()
        {
            _input = new GameInput(_actions, InputContext.Flight);

            _input.PushUI();

            Assert.That(_actions.FindActionMap("Flight").enabled, Is.False);
            Assert.That(_actions.FindActionMap("UI").enabled, Is.True);
            Assert.That(_input.Move, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Constructor_AnyContext_OnlyThatMapEnabled()
        {
            _input = new GameInput(_actions, InputContext.Walk);

            foreach (var map in _actions.actionMaps)
            {
                Assert.That(map.enabled, Is.EqualTo(map.name == "Walk"), map.name);
            }
        }

        [Test]
        public void PopUI_LastPanelClosed_ReturnsToBaseContext()
        {
            _input = new GameInput(_actions, InputContext.Walk);
            _input.PushUI();

            _input.PopUI();

            Assert.That(_input.Context, Is.EqualTo(InputContext.Walk));
            Assert.That(_actions.FindActionMap("Walk").enabled, Is.True);
            Assert.That(_actions.FindActionMap("UI").enabled, Is.False);
        }

        [Test]
        public void PopUI_OneOfTwoPanelsClosed_StaysInUI()
        {
            _input = new GameInput(_actions, InputContext.Flight);
            _input.PushUI();
            _input.PushUI();

            _input.PopUI();

            Assert.That(_input.Context, Is.EqualTo(InputContext.UI));
        }

        [Test]
        public void PopUI_NoPanelOpen_ReturnsFalseAndKeepsContext()
        {
            _input = new GameInput(_actions, InputContext.Flight);

            var popped = _input.PopUI();

            Assert.That(popped, Is.False);
            Assert.That(_input.Context, Is.EqualTo(InputContext.Flight));
        }

        [Test]
        public void SetBaseContext_WhilePanelOpen_AppliedWhenPanelCloses()
        {
            _input = new GameInput(_actions, InputContext.Flight);
            _input.PushUI();

            _input.SetBaseContext(InputContext.Walk);

            Assert.That(_input.Context, Is.EqualTo(InputContext.UI));
            _input.PopUI();
            Assert.That(_input.Context, Is.EqualTo(InputContext.Walk));
        }

        [Test]
        public void PushUI_FromFlight_PublishesContextChangedOnce()
        {
            _input = new GameInput(_actions, InputContext.Flight);
            var events = 0;
            var last = default(InputContextChangedEvent);
            void Handler(InputContextChangedEvent evt) { events++; last = evt; }
            EventBus<InputContextChangedEvent>.Subscribe(Handler);

            _input.PushUI();
            _input.PushUI();

            Assert.That(events, Is.EqualTo(1));
            Assert.That(last.Previous, Is.EqualTo(InputContext.Flight));
            Assert.That(last.Current, Is.EqualTo(InputContext.UI));
        }

        [Test]
        public void Actions_EveryFlightCommand_BoundInTheFlightMap()
        {
            var flight = _actions.FindActionMap("Flight");
            foreach (InputCommand command in Enum.GetValues(typeof(InputCommand)))
            {
                if (command is InputCommand.Submit or InputCommand.Cancel
                    or InputCommand.PreviousPage or InputCommand.NextPage or InputCommand.ResetSetting
                    or InputCommand.Run or InputCommand.FilmAdvance)
                {
                    continue;
                }
                var action = flight.FindAction(command.ToString());
                Assert.That(action, Is.Not.Null, command.ToString());
                Assert.That(action.bindings.Count, Is.GreaterThan(0), command.ToString());
            }
        }

        [Test]
        public void Actions_Run_BindsBothShiftsAndRightShoulderOnlyInWalk()
        {
            var walk = _actions.FindActionMap("Walk");
            var run = walk.FindAction("Run");
            Assert.That(run.type, Is.EqualTo(InputActionType.Button));
            Assert.That(run.bindings.Select(binding => binding.path), Is.EquivalentTo(new[]
            {
                "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/rightShoulder"
            }));
            Assert.That(_actions.FindActionMap("Flight").FindAction("Run"), Is.Null);
            Assert.That(_actions.FindActionMap("UI").FindAction("Run"), Is.Null);
        }

        [Test]
        public void Actions_FilmAdvance_UsesTheUiMapOnly()
        {
            var action = _actions.FindActionMap("UI").FindAction("FilmAdvance");
            Assert.That(action, Is.Not.Null);
            Assert.That(action.bindings.Select(binding => binding.path), Does.Contain("<Keyboard>/anyKey"));
            Assert.That(action.bindings.Select(binding => binding.path), Does.Contain("<Gamepad>/buttonSouth"));
            Assert.That(_actions.FindActionMap("Flight").FindAction("FilmAdvance"), Is.Null);
            Assert.That(_actions.FindActionMap("Walk").FindAction("FilmAdvance"), Is.Null);
        }

        [Test]
        public void Actions_EveryContextAndCommand_ExistInTheGameAsset()
        {
            foreach (InputContext context in Enum.GetValues(typeof(InputContext)))
            {
                Assert.That(_actions.FindActionMap(context.ToString()), Is.Not.Null, context.ToString());
            }
            foreach (InputCommand command in Enum.GetValues(typeof(InputCommand)))
            {
                Assert.That(_actions.FindAction(command.ToString()), Is.Not.Null, command.ToString());
            }
        }
    }
}
