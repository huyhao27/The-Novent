using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Input
{
    /// <summary>Registers IPlayerCommands. Scenes still need a GameInputRoot for IGameInput.</summary>
    [Serializable]
    public sealed class InputModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISimulation) };

        [NonSerialized] private PlayerCommands _commands;
        [NonSerialized] private MapKeys _mapKeys;
        [NonSerialized] private GameObject _sampler;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _commands = new PlayerCommands(HoldFactsReader.Read);
            Services.Register<IPlayerCommands>(_commands);
            _mapKeys = new MapKeys();
            Services.Register<IMapKeys>(_mapKeys);
            Services.Get<ISimulation>().Add(_commands);

            if (!Application.isPlaying)
            {
                return;
            }
            _sampler = new GameObject("[PlayerInput]");
            Object.DontDestroyOnLoad(_sampler);
            _sampler.AddComponent<InputSampler>().Bind(_commands, _mapKeys);
        }

        public void Uninstall()
        {
            if (Services.TryGet<ISimulation>(out var simulation))
            {
                simulation.Remove(_commands);
            }
            Services.Unregister<IPlayerCommands>();
            Services.Unregister<IMapKeys>();
            _mapKeys?.Dispose();
            _mapKeys = null;
            if (_sampler != null && Application.isPlaying)
            {
                Object.Destroy(_sampler);
            }
            _sampler = null;
            _commands = null;
        }
    }
}
