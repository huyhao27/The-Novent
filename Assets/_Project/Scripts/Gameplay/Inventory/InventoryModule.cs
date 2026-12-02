using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Inventory;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Registers IInventory, IInventoryAuthority and ISyncedInventory: per-player Khoi bags and
    /// shared station storage, run by the host.
    /// </summary>
    [Serializable]
    public sealed class InventoryModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IRequestChannel), typeof(INetSession), typeof(SaveService) };

        [SerializeField] private InventoryConfig _config;

        [NonSerialized] private InventoryService _service;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            IItemVolumeProvider volumes;
            int defaultBagCapacity;
            int storageCapacity;

            if (_config != null)
            {
                volumes = _config;
                defaultBagCapacity = _config.DefaultBagCapacity;
                storageCapacity = _config.StorageCapacity;
            }
            else
            {
                Debug.LogWarning("InventoryModule: no InventoryConfig assigned in ModuleCatalog; using GDD MVP defaults.");
                volumes = ItemVolumeTable.CreateDefault();
                defaultBagCapacity = InventoryService.DefaultBagCapacity;
                storageCapacity = 0;
            }

            _service = new InventoryService(
                Services.Get<IRequestChannel>(),
                () => Services.Get<INetSession>(),
                Services.Get<SaveService>(),
                volumes,
                defaultBagCapacity,
                storageCapacity);

            Services.Register<IInventory>(_service);
            Services.Register<IInventoryAuthority>(_service);
            Services.Register<ISyncedInventory>(_service);
        }

        public void Uninstall()
        {
            Services.Unregister<IInventory>();
            Services.Unregister<IInventoryAuthority>();
            Services.Unregister<ISyncedInventory>();
            _service?.Dispose();
            _service = null;
        }
    }
}
