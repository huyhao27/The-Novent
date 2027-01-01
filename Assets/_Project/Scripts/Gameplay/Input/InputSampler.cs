using Novent.Core;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Input
{
    /// <summary>Feeds PlayerCommands once per frame. Created once by InputModule.</summary>
    // Before the simulation driver, so a press reaches the steps of the same frame.
    [DefaultExecutionOrder(-75)]
    public sealed class InputSampler : MonoBehaviour
    {
        private PlayerCommands _commands;
        private MapKeys _mapKeys;

        public void Bind(PlayerCommands commands, MapKeys mapKeys)
        {
            _commands = commands;
            _mapKeys = mapKeys;
        }

        private void Update()
        {
            if (_commands == null)
            {
                return;
            }
            // Looked up each frame on purpose: input and camera belong to the loaded scene and change with it.
            Services.TryGet<IGameInput>(out var input);
            Services.TryGet<IAimProjector>(out var projector);
            _mapKeys.Sample(Time.unscaledTime);
            Services.TryGet<IFlyers>(out var flyers);
            Services.TryGet<IGear>(out var gear);
            _commands.Sample(input, projector, _mapKeys.IsMapOpen, _mapKeys.IsArrowHeld,
                flyers?.Local?.Position, gear?.Belt);
        }
    }
}
