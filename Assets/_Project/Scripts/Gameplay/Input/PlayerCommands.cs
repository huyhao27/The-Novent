using System;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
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
        // Web 164: radial stick threshold and distance of the virtual cursor, in u.
        private const float AimThreshold = 0.35f;
        private const float StickAimDistance = 8f;

        private readonly Func<HoldFacts> _readHoldFacts;
        private readonly TapLatch _fireTap = new();
        private readonly TapLatch _interactTap = new();
        private readonly TapLatch _recallTap = new();
        private readonly TapLatch _bottleTap = new();
        private readonly TapLatch _shareTap = new();
        private PlayerCommand _frame;
        private Func<PlayerCommand> _override;
        private IGameInput _aimInput;
        private bool _hasUsedStick;
        private bool _hasUsedPointer;
        private bool _isFireStale;
        private bool _isInteractStale;
        private bool _isRecallStale;
        private bool _isBottleStale;
        private bool _isShareStale;
        private bool _isRecallPressed;
        private bool _isBottlePressed;
        private bool _isSharePressed;
        private bool _needsFilmReset;

        /// <param name="readHoldFacts">Read once per step; null = keys are always held by hand.</param>
        public PlayerCommands(Func<HoldFacts> readHoldFacts = null)
        {
            _readHoldFacts = readHoldFacts;
        }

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
        /// <param name="isMapOpen">The open map keeps the wheel and the click.</param>
        /// <param name="isMapTurning">The arrows go through the map's landmarks and must not steer.</param>
        public void Sample(IGameInput input, IAimProjector projector, bool isMapOpen = false, bool isMapTurning = false,
            Vector2? playerPosition = null, IToolbelt belt = null)
        {
            if (_aimInput != input)
            {
                _aimInput = input;
                _hasUsedStick = _hasUsedPointer = false;
            }
            if (input == null || input.Context == InputContext.UI || input.IsCameraFilmBlocking)
            {
                ClearControls();
                return;
            }

            _frame.Move = ToPlane(isMapTurning ? Vector2.zero : input.Move, projector != null ? projector.YawDegrees : 0f);
            _frame.RunHeld = input.Context == InputContext.Walk && input.IsHeld(InputCommand.Run);
            SampleAim(input, projector, playerPosition, belt);

            _isFireStale |= isMapOpen;
            _frame.FireHeld = !isMapOpen && Held(input, InputCommand.Attack, ref _isFireStale);
            _frame.InteractHeld = Held(input, InputCommand.Interact, ref _isInteractStale);
            _frame.RecallHeld = Held(input, InputCommand.Recall, ref _isRecallStale);
            _frame.BottleHeld = Held(input, InputCommand.Bottle, ref _isBottleStale);
            _frame.ShareHeld = Held(input, InputCommand.ShareOxygen, ref _isShareStale);

            _frame.FirePressed |= !isMapOpen && input.WasPressed(InputCommand.Attack);
            _frame.InteractPressed |= input.WasPressed(InputCommand.Interact);
            _frame.DashPressed |= input.WasPressed(InputCommand.Dash);
            _frame.DeclinePressed |= input.WasPressed(InputCommand.Decline);
            _frame.PingPressed |= input.WasPressed(InputCommand.Ping);
            _isRecallPressed |= input.WasPressed(InputCommand.Recall);
            _isBottlePressed |= input.WasPressed(InputCommand.Bottle);
            _isSharePressed |= input.WasPressed(InputCommand.ShareOxygen);

            for (var slot = InputCommand.Slot1; slot <= InputCommand.Slot4; slot++)
            {
                if (input.WasPressed(slot))
                {
                    _frame.Slot = slot - InputCommand.Slot1 + 1;
                }
            }

            if (input.DigitPressed > 0)
            {
                _frame.Digit = input.DigitPressed;
            }
            // Wheel down moves to the next slot.
            if (input.Scroll != 0f && !isMapOpen)
            {
                _frame.SlotStep = input.Scroll < 0f ? 1 : -1;
            }
        }

        private void SampleAim(IGameInput input, IAimProjector projector, Vector2? playerPosition, IToolbelt belt)
        {
            _frame.AimPoint = default;
            _frame.StickAimOffset = default;
            _frame.IsStickAimSource = false;
            _frame.IsAiming = false;
            var isFlying = input.Context == InputContext.Flight;
            if (isFlying && input.DidUseAimPointer)
            {
                _hasUsedStick = false;
                _hasUsedPointer = true;
            }

            var stick = isFlying ? input.AimStick : Vector2.zero;
            if (stick.sqrMagnitude > AimThreshold * AimThreshold)
            {
                _hasUsedStick = true;
                _frame.IsStickAimSource = true;
                if (projector != null && playerPosition is Vector2 origin)
                {
                    var direction = ToPlane(stick, projector.YawDegrees).normalized;
                    direction = belt != null ? belt.AssistStickAim(origin, direction) : direction;
                    _frame.StickAimOffset = direction * StickAimDistance;
                    _frame.AimPoint = origin + _frame.StickAimOffset;
                    _frame.IsAiming = true;
                }
            }
            else if ((!isFlying || (!_hasUsedStick && _hasUsedPointer)) && projector != null)
            {
                _frame.IsAiming = projector.TryGetPointerOnPlane(input.PointerPosition, out _frame.AimPoint);
            }
            else
            {
                _frame.IsStickAimSource = isFlying && _hasUsedStick;
            }
        }

        public void Step(float deltaTime)
        {
            if (_needsFilmReset || _aimInput?.IsCameraFilmBlocking == true)
            {
                ClearControls();
                Current = new PlayerCommand { IsInputReset = true };
                _needsFilmReset = false;
                return;
            }
            if (_override != null)
            {
                ReleaseTaps();
                Current = _override();
            }
            else
            {
                Current = WithTaps(_frame, deltaTime);
            }
            _frame.FirePressed = false;
            _frame.InteractPressed = false;
            _frame.DashPressed = false;
            _frame.DeclinePressed = false;
            _frame.PingPressed = false;
            _frame.Slot = 0;
            _frame.SlotStep = 0;
            _frame.Digit = 0;
            _isRecallPressed = _isBottlePressed = _isSharePressed = false;
        }

        public void ResetAfterCameraFilm()
        {
            ClearControls();
            _needsFilmReset = true;
        }

        private void ClearControls()
        {
            _frame = default;
            _isFireStale = _isInteractStale = _isRecallStale = _isBottleStale = _isShareStale = true;
            _isRecallPressed = _isBottlePressed = _isSharePressed = false;
            ReleaseTaps();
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

        private PlayerCommand WithTaps(PlayerCommand command, float deltaTime)
        {
            var facts = _readHoldFacts != null ? _readHoldFacts() : default;
            if (!facts.IsTapToHold)
            {
                ReleaseTaps();
                return command;
            }
            command.InteractHeld = _interactTap.Step(command.InteractPressed, facts.Running == InteractionButton.Interact, deltaTime);
            command.RecallHeld = _recallTap.Step(_isRecallPressed, facts.Running == InteractionButton.Recall, deltaTime);
            command.BottleHeld = _bottleTap.Step(_isBottlePressed, facts.Running == InteractionButton.Bottle, deltaTime);
            command.ShareHeld = _shareTap.Step(_isSharePressed, facts.IsSharing || facts.Running == InteractionButton.Share, deltaTime);
            if (facts.DoesToolHold)
            {
                command.FireHeld = _fireTap.Step(command.FirePressed, facts.IsToolWorking, deltaTime);
            }
            else
            {
                _fireTap.Release();
            }
            return command;
        }

        private void ReleaseTaps()
        {
            _fireTap.Release();
            _interactTap.Release();
            _recallTap.Release();
            _bottleTap.Release();
            _shareTap.Release();
        }

        private static bool Held(IGameInput input, InputCommand command, ref bool isStale)
        {
            var isHeld = input.IsHeld(command);
            isStale &= isHeld && !input.WasPressed(command);
            return isHeld && !isStale;
        }
    }
}
