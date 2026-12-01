using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Scenes;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using UnityEngine.SceneManagement;

namespace Novent.Gameplay.Flow
{
    /// <summary>Registers ISceneFlow: MainMenu → Station ↔ Expedition, the host leads, clients follow.</summary>
    [Serializable]
    public sealed class FlowModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IRequestChannel), typeof(SceneLoader), typeof(ISessionLauncher) };

        [NonSerialized] private SceneFlow _flow;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _flow = new SceneFlow(
                Services.Get<IRequestChannel>(),
                Services.Get<SceneLoader>(),
                Services.Get<ISessionLauncher>(),
                () => SceneManager.GetActiveScene().name,
                () => Services.Get<INetSession>());
            Services.Register<ISceneFlow>(_flow);
        }

        public void Uninstall()
        {
            Services.Unregister<ISceneFlow>();
            _flow?.Dispose();
            _flow = null;
        }
    }
}
