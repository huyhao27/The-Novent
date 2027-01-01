using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Simulation
{
    /// <summary>Registers ISimulation and creates the one object that drives it.</summary>
    [Serializable]
    public sealed class SimulationModule : IGameModule
    {
        [NonSerialized] private GameObject _driver;

        public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

        public void Install()
        {
            var simulation = new Simulation(
                canPause: () => INetSession.IsAlone(Services.TryGet(out INetSession session) ? session : null));
            Services.Register<ISimulation>(simulation);

            // Edit mode (tests) has no frames; tests step the simulation themselves.
            if (!Application.isPlaying)
            {
                return;
            }
            _driver = new GameObject("[Simulation]");
            Object.DontDestroyOnLoad(_driver);
            _driver.AddComponent<SimulationDriver>().Bind(simulation);
        }

        public void Uninstall()
        {
            Services.Unregister<ISimulation>();
            if (_driver != null && Application.isPlaying)
            {
                Object.Destroy(_driver);
            }
            _driver = null;
        }
    }
}
