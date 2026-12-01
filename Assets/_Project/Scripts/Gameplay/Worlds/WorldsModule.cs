using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Worlds
{
    /// <summary>Registers IWorldLibrary: create, list, open and save worlds on the host.</summary>
    [Serializable]
    public sealed class WorldsModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISaveStore), typeof(SaveService), typeof(INetSession) };

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            Services.Register<IWorldLibrary>(new WorldLibrary(
                Services.Get<ISaveStore>(), Services.Get<SaveService>(), () => Services.Get<INetSession>()));
        }

        public void Uninstall()
        {
            Services.Unregister<IWorldLibrary>();
        }
    }
}
