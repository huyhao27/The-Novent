using Novent.Core;
using Novent.Gameplay.Shared.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Put one in each scene. Owns the GameInput for that scene and registers it as IGameInput, so
    /// other modules read input through Services.Get&lt;IGameInput&gt;() without referencing this module.
    /// </summary>
    // Registers before default-order scripts run Awake, so they can cache IGameInput there.
    [DefaultExecutionOrder(-100)]
    public sealed class GameInputRoot : MonoBehaviour
    {
        [Tooltip("NoventInput.inputactions: maps Flight, Walk, UI.")]
        [SerializeField] private InputActionAsset _actions;

        [Tooltip("Context when no panel is open: Flight outside, Walk in the station, UI in menus.")]
        [SerializeField] private InputContext _startContext = InputContext.UI;

        private GameInput _input;

        private void Awake()
        {
            if (_actions == null)
            {
                Debug.LogError($"{name}: GameInputRoot needs the game's InputActionAsset.", this);
                return;
            }
            if (Services.TryGet<IGameInput>(out _))
            {
                Debug.LogError($"Two GameInputRoots are active; {name} is ignored. Keep one per scene.", this);
                return;
            }
            _input = new GameInput(_actions, _startContext);
            Services.Register<IGameInput>(_input);
        }

        private void OnDestroy()
        {
            if (_input == null)
            {
                return;
            }
            if (Services.TryGet<IGameInput>(out var registered) && registered == _input)
            {
                Services.Unregister<IGameInput>();
            }
            _input.Dispose();
        }
    }
}
