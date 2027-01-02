using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>Registers the crew's day.</summary>
    [Serializable]
    public sealed class DayCycleModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IRequestChannel), typeof(SaveService), typeof(IStationAccess)
        };

        [NonSerialized] private DayCycleService _day;
        [NonSerialized] private WorldSection<DayCycleSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _day = new DayCycleService(Services.Get<IRequestChannel>(), Services.Get<IStationAccess>());
            _day.NeedsCrewVote = () => Services.TryGet<INetSession>(out var session) && session.Players.Count > 1;
            _day.TryQueueBeforeSleep = () => Services.TryGet<IVipTrade>(out var vip) && vip.TryQueueBeforeSleep();
            _section = new WorldSection<DayCycleSaveData>(
                Services.Get<SaveService>(), DayCycleSaveData.Key, _day.Capture, _day.Restore);
            Services.Register<IDayCycle>(_day);
            Services.Register<IDayCycleAuthority>(_day);
            Services.Register<ISyncedDayCycle>(_day);
        }

        public void Uninstall()
        {
            Services.Unregister<ISyncedDayCycle>();
            Services.Unregister<IDayCycleAuthority>();
            Services.Unregister<IDayCycle>();
            _section?.Dispose();
            _section = null;
            _day?.Dispose();
            _day = null;
        }
    }
}
