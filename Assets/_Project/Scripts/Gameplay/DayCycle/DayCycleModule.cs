using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>Registers IDayCycle: the five-phase day, run by the host.</summary>
    [Serializable]
    public sealed class DayCycleModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IRequestChannel), typeof(INetSession) };

        [NonSerialized] private DayCycleService _service;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _service = new DayCycleService(Services.Get<IRequestChannel>(), () => Services.Get<INetSession>());
            Services.Register<IDayCycle>(_service);
            Services.Register(_service);
        }

        public void Uninstall()
        {
            Services.Unregister<IDayCycle>();
            Services.Unregister<DayCycleService>();
            _service?.Dispose();
            _service = null;
        }
    }
}
