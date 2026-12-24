using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Simulation;

namespace Novent.Gameplay.Interaction
{
    /// <summary>Registers IInteractions.</summary>
    [Serializable]
    public sealed class InteractionModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISimulation), typeof(IPlayerCommands) };

        [NonSerialized] private Interactions _interactions;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _interactions = new Interactions(Services.Get<IPlayerCommands>());
            Services.Register<IInteractions>(_interactions);
            Services.Get<ISimulation>().Add(_interactions);
        }

        public void Uninstall()
        {
            if (Services.TryGet<ISimulation>(out var simulation))
            {
                simulation.Remove(_interactions);
            }
            Services.Unregister<IInteractions>();
            _interactions = null;
        }
    }
}
