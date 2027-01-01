using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Station
{
    /// <summary>Registers the station's rooms and the "crew is inside" check.</summary>
    [Serializable]
    public sealed class StationModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IRequestChannel), typeof(SaveService), typeof(IStorageAuthority),
            typeof(IMaterialPlanner), typeof(IStory)
        };

        [NonSerialized] private StationService _station;
        [NonSerialized] private WorldSection<StationSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var access = new StationAccess(
                () => Services.TryGet<IExpedition>(out var expedition) ? expedition : null,
                () => Services.TryGet<ITrade>(out var trade) ? trade : null,
                () => Services.TryGet<IStationReach>(out var reach) ? reach : null);
            _station = new StationService(
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>(),
                Services.Get<IStorageAuthority>(),
                Services.Get<IMaterialPlanner>(),
                Services.Get<IStory>(),
                access);
            _section = new WorldSection<StationSaveData>(
                Services.Get<SaveService>(), StationSaveData.Key, _station.Capture, _station.Restore);
            Services.Register<IStationAccess>(access);
            Services.Register<IStation>(_station);
            Services.Register(StationStateSection<IStation>.Create(_station.CaptureSnapshot, _station.ApplySnapshot));
        }

        public void Uninstall()
        {
            Services.Unregister<StationStateSection<IStation>>();
            Services.Unregister<IStation>();
            Services.Unregister<IStationAccess>();
            _section?.Dispose();
            _section = null;
            _station?.Dispose();
            _station = null;
        }
    }
}
