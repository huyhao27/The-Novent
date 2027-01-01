using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Equipment
{
    /// <summary>Registers owned tools, suit upgrades and each player's loadout.</summary>
    [Serializable]
    public sealed class EquipmentModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IContentFiles), typeof(IRequestChannel), typeof(SaveService),
            typeof(IStorageAuthority), typeof(IMaterialPlanner), typeof(IStation), typeof(IStationAccess), typeof(IStory)
        };

        [NonSerialized] private EquipmentService _equipment;
        [NonSerialized] private WorldSection<EquipmentSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            _equipment = new EquipmentService(
                content,
                Services.Get<IRequestChannel>(),
                Services.Get<IStorageAuthority>(),
                Services.Get<IMaterialPlanner>(),
                Services.Get<IStation>(),
                Services.Get<IStationAccess>(),
                Services.Get<IStory>(),
                FlyerStatsTable.Load(content, Services.Get<IContentFiles>()),
                () => Services.Get<INetSession>());
            _section = new WorldSection<EquipmentSaveData>(
                Services.Get<SaveService>(), EquipmentSaveData.Key, _equipment.Capture, _equipment.Restore);
            Services.Register<IEquipment>(_equipment);
            Services.Register(StationStateSection<IEquipment>.Create(_equipment.CaptureSnapshot, _equipment.ApplySnapshot));
            Services.Register<IEquipmentAuthority>(_equipment);
        }

        public void Uninstall()
        {
            Services.Unregister<IEquipmentAuthority>();
            Services.Unregister<StationStateSection<IEquipment>>();
            Services.Unregister<IEquipment>();
            _section?.Dispose();
            _section = null;
            _equipment?.Dispose();
            _equipment = null;
        }
    }
}
