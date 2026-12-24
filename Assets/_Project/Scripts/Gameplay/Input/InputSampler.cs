using Novent.Core;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Gameplay.Input
{
    /// <summary>Feeds PlayerCommands once per frame. Created once by InputModule.</summary>
    // Before the simulation driver, so a press reaches the steps of the same frame.
    [DefaultExecutionOrder(-75)]
    public sealed class InputSampler : MonoBehaviour
    {
        private PlayerCommands _commands;

        public void Bind(PlayerCommands commands)
        {
            _commands = commands;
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
            _commands.Sample(input, projector);
        }
    }
}
