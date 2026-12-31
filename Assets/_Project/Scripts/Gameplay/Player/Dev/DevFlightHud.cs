using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// On-screen readout for tuning flight in test scenes: speed, state and the measured slide of the
    /// last stop, to check the GDD MVP criterion "stop within 0.5 u with Brake". Listens to the
    /// movement event like any other module would. IMGUI on purpose: dev only, no UI module dependency.
    /// </summary>
    public sealed class DevFlightHud : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerMovementConfig _config;

        private Vector3 _stopStartPosition;
        private bool _isMeasuringStop;
        private bool _stopUsedBrake;
        private float _lastStopDistance = -1f;
        private bool _lastStopUsedBrake;
        private GUIStyle _style;

        private void OnEnable()
        {
            EventBus<PlayerMovementStateChangedEvent>.Subscribe(HandleMovementStateChanged);
        }

        private void OnDisable()
        {
            EventBus<PlayerMovementStateChangedEvent>.Unsubscribe(HandleMovementStateChanged);
        }

        private void HandleMovementStateChanged(PlayerMovementStateChangedEvent evt)
        {
            if (_motor == null)
            {
                return;
            }
            if (evt.Previous == PlayerMovementState.Thrusting)
            {
                _stopStartPosition = _motor.transform.position;
                _isMeasuringStop = true;
                _stopUsedBrake = false;
            }
            if (evt.Current == PlayerMovementState.Braking)
            {
                _stopUsedBrake = true;
            }
            if (evt.Current == PlayerMovementState.Idle && _isMeasuringStop)
            {
                _lastStopDistance = Vector3.Distance(_stopStartPosition, _motor.transform.position);
                _lastStopUsedBrake = _stopUsedBrake;
                _isMeasuringStop = false;
            }
            if (evt.Current == PlayerMovementState.Thrusting)
            {
                _isMeasuringStop = false;
            }
        }

        private void OnGUI()
        {
            if (_motor == null || _motor.Model == null || _config == null)
            {
                return;
            }
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };

            var model = _motor.Model;
            var lastStop = _lastStopDistance < 0f
                ? "-"
                : $"{_lastStopDistance:0.00} u ({(_lastStopUsedBrake ? "Brake" : "coast")})";
            var text =
                "WASD / Arrows: fly    Space (hold): Brake\n" +
                $"Speed {model.Speed:0.00} / {_config.MaxSpeed:0.0} u/s    State {model.State}\n" +
                $"Coast slide from top speed {PlayerMovementModel.EstimateCoastDistance(_config, _config.MaxSpeed):0.00} u    " +
                $"Brake slide {PlayerMovementModel.StoppingDistance(_config.MaxSpeed, _config.BrakeDeceleration):0.00} u\n" +
                $"Last stop slide: {lastStop}";
            GUI.Label(new Rect(16f, 12f, 900f, 120f), text, _style);
        }
    }
}
