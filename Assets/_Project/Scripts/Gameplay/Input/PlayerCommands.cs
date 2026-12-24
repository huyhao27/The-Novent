using System;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Turns per-frame input into one command per simulation step. Sample runs every frame and latches
    /// presses; Step hands them out once and forgets them.
    /// </summary>
    public sealed class PlayerCommands : IPlayerCommands, ISimulationSystem
    {
        private PlayerCommand _frame;
        private Func<PlayerCommand> _override;
        private bool _isFireStale;
        private bool _isInteractStale;
        private bool _isRecallStale;
        private bool _isBottleStale;
        private bool _isShareStale;

        public PlayerCommand Current { get; private set; }

        public int Order => SimulationOrder.Input;

        public bool IsRunning => true;

        public void SetOverride(Func<PlayerCommand> source)
        {
            _override = source;
            _frame = default;
        }

        /// <param name="input">Null while no scene owns input.</param>
        /// <param name="projector">Null without a camera: the stick is not turned and there is no aim.</param>
        public void Sample(IGameInput input, IAimProjector projector)
        {
            if (input == null || input.Context == InputContext.UI)
            {
                _frame = default;
                // A key or click that was busy with a panel must be let go before it drives the game.
                _isFireStale = _isInteractStale = _isRecallStale = _isBottleStale = _isShareStale = true;
                return;
            }

            _frame.Move = ToPlane(input.Move, projector != null ? projector.YawDegrees : 0f);
            _frame.AimPoint = default;
            _frame.IsAiming = projector != null
                && projector.TryGetPointerOnPlane(input.PointerPosition, out _frame.AimPoint);

            _frame.BrakeHeld = input.IsHeld(InputCommand.Brake);
            _frame.FireHeld = Held(input, InputCommand.Attack, ref _isFireStale);
            _frame.InteractHeld = Held(input, InputCommand.Interact, ref _isInteractStale);
            _frame.RecallHeld = Held(input, InputCommand.Recall, ref _isRecallStale);
            _frame.BottleHeld = Held(input, InputCommand.Bottle, ref _isBottleStale);
            _frame.ShareHeld = Held(input, InputCommand.ShareOxygen, ref _isShareStale);

            _frame.FirePressed |= input.WasPressed(InputCommand.Attack);
            _frame.InteractPressed |= input.WasPressed(InputCommand.Interact);
            _frame.DashPressed |= input.WasPressed(InputCommand.Dash);
            _frame.DeclinePressed |= input.WasPressed(InputCommand.Decline);
            _frame.PingPressed |= input.WasPressed(InputCommand.Ping);

            for (var slot = InputCommand.Slot1; slot <= InputCommand.Slot4; slot++)
            {
                if (input.WasPressed(slot))
                {
                    _frame.Slot = slot - InputCommand.Slot1 + 1;
                }
            }

            // Wheel down moves to the next slot.
            if (input.Scroll != 0f)
            {
                _frame.SlotStep = input.Scroll < 0f ? 1 : -1;
            }
        }

        public void Step(float deltaTime)
        {
            Current = _override != null ? _override() : _frame;
            _frame.FirePressed = false;
            _frame.InteractPressed = false;
            _frame.DashPressed = false;
            _frame.DeclinePressed = false;
            _frame.PingPressed = false;
            _frame.Slot = 0;
            _frame.SlotStep = 0;
        }

        /// <summary>Screen directions to the XZ plane for a camera turned by yaw; length at most 1.</summary>
        public static Vector2 ToPlane(Vector2 screen, float yawDegrees)
        {
            var radians = yawDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            var plane = new Vector2(screen.x * cos + screen.y * sin, -screen.x * sin + screen.y * cos);
            return Vector2.ClampMagnitude(plane, 1f);
        }

        private static bool Held(IGameInput input, InputCommand command, ref bool isStale)
        {
            var isHeld = input.IsHeld(command);
            isStale &= isHeld;
            return isHeld && !isStale;
        }
    }
}
