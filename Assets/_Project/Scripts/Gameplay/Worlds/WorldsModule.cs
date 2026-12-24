using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.Worlds
{
    /// <summary>Registers IWorldLibrary: create, list, open and save worlds on the host, and saves at checkpoints.</summary>
    [Serializable]
    public sealed class WorldsModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISaveStore), typeof(SaveService), typeof(INetSession) };

        [NonSerialized] private AutosaveQueue _autosave;
        [NonSerialized] private AutosaveDriver _driver;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var worlds = new WorldLibrary(
                Services.Get<ISaveStore>(), Services.Get<SaveService>(), () => Services.Get<INetSession>());
            _autosave = new AutosaveQueue(worlds, () => Services.Get<INetSession>());
            // EditMode tests install modules too; there are no frames to save at the end of.
            if (Application.isPlaying)
            {
                _driver = AutosaveDriver.Create(_autosave);
            }
            Services.Register<IWorldLibrary>(worlds);
        }

        public void Uninstall()
        {
            Services.Unregister<IWorldLibrary>();
            _autosave?.Dispose();
            _autosave = null;
            if (_driver != null)
            {
                UnityEngine.Object.Destroy(_driver.gameObject);
            }
            _driver = null;
        }
    }
}
