using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Workshop;

namespace Novent.Gameplay.Workshop
{
    /// <summary>Registers the workshop. It keeps no state: storage and equipment hold what it makes.</summary>
    [Serializable]
    public sealed class WorkshopModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IRequestChannel), typeof(IStorageAuthority), typeof(IMaterialPlanner),
            typeof(IStation), typeof(IStationAccess), typeof(IEquipmentAuthority)
        };

        [NonSerialized] private WorkshopService _workshop;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _workshop = new WorkshopService(
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>(),
                Services.Get<IStorageAuthority>(),
                Services.Get<IMaterialPlanner>(),
                Services.Get<IStation>(),
                Services.Get<IStationAccess>(),
                Services.Get<IEquipmentAuthority>());
            _workshop.VipTrade = () => Services.TryGet<IVipTrade>(out var vip) ? vip : null;
            Services.Register<IWorkshop>(_workshop);
        }

        public void Uninstall()
        {
            Services.Unregister<IWorkshop>();
            _workshop?.Dispose();
            _workshop = null;
        }
    }
}
