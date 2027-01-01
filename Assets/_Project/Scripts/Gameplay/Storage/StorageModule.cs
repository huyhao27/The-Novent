using Novent.Gameplay.Shared.Station;
using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Storage
{
    /// <summary>Registers the crew's storage and the material planner every station feature pays through.</summary>
    [Serializable]
    public sealed class StorageModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IContentDatabase), typeof(SaveService) };

        [NonSerialized] private StorageService _storage;
        [NonSerialized] private WorldSection<StorageSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            _storage = new StorageService(content);
            _section = new WorldSection<StorageSaveData>(
                Services.Get<SaveService>(), StorageSaveData.Key, _storage.Capture, _storage.Restore);
            Services.Register<IStorage>(_storage);
            Services.Register(StationStateSection<IStorage>.Create(_storage.Capture, _storage.Restore));
            Services.Register<IStorageAuthority>(_storage);
            Services.Register<IMaterialPlanner>(new MaterialPlanner(content, _storage));
        }

        public void Uninstall()
        {
            Services.Unregister<IMaterialPlanner>();
            Services.Unregister<IStorageAuthority>();
            Services.Unregister<StationStateSection<IStorage>>();
            Services.Unregister<IStorage>();
            _section?.Dispose();
            _section = null;
            _storage?.Dispose();
            _storage = null;
        }
    }
}
