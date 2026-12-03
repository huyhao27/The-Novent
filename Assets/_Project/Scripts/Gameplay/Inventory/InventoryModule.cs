using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Inventory;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Registers IInventory, IInventoryAuthority, ISyncedInventory (per-player Khoi bags and
    /// shared station storage) and IToolBelt, IToolBeltAuthority, ISyncedToolBelt (per-player
    /// tool belts and shared rack slot count), run by the host.
    /// </summary>
    [Serializable]
    public sealed class InventoryModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IRequestChannel), typeof(INetSession), typeof(SaveService) };

        [SerializeField] private InventoryConfig _config;

        [NonSerialized] private InventoryService _service;
        [NonSerialized] private ToolBeltService _toolBelt;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            IItemVolumeProvider volumes;
            int defaultBagCapacity;
            int storageCapacity;
            IToolCatalogProvider toolCatalog;
            int defaultToolBeltSlots;

            if (_config != null)
            {
                volumes = _config;
                defaultBagCapacity = _config.DefaultBagCapacity;
                storageCapacity = _config.StorageCapacity;
                toolCatalog = _config;
                defaultToolBeltSlots = _config.DefaultToolBeltSlots;
            }
            else
            {
                Debug.LogWarning("InventoryModule: no InventoryConfig assigned in ModuleCatalog; using GDD MVP defaults.");
                volumes = ItemVolumeTable.CreateDefault();
                defaultBagCapacity = InventoryService.DefaultBagCapacity;
                storageCapacity = 0;
                toolCatalog = ToolCatalogTable.CreateDefault();
                defaultToolBeltSlots = ToolBeltService.DefaultSlotCount;
            }

            var requests = Services.Get<IRequestChannel>();
            Func<INetSession> sessionProvider = () => Services.Get<INetSession>();
            var save = Services.Get<SaveService>();
            bool CanAccessStationInventory() => !Services.TryGet<IDayCycle>(out var day) || !day.IsTripActive;

            _service = new InventoryService(
                requests,
                sessionProvider,
                save,
                volumes,
                defaultBagCapacity,
                storageCapacity,
                CanAccessStationInventory);

            _toolBelt = new ToolBeltService(
                requests,
                sessionProvider,
                save,
                toolCatalog,
                defaultToolBeltSlots,
                CanAccessStationInventory);

            Services.Register<IInventory>(_service);
            Services.Register<IInventoryAuthority>(_service);
            Services.Register<ISyncedInventory>(_service);
            Services.Register<IToolBelt>(_toolBelt);
            Services.Register<IToolBeltAuthority>(_toolBelt);
            Services.Register<ISyncedToolBelt>(_toolBelt);
        }

        public void Uninstall()
        {
            Services.Unregister<IInventory>();
            Services.Unregister<IInventoryAuthority>();
            Services.Unregister<ISyncedInventory>();
            Services.Unregister<IToolBelt>();
            Services.Unregister<IToolBeltAuthority>();
            Services.Unregister<ISyncedToolBelt>();
            _service?.Dispose();
            _service = null;
            _toolBelt?.Dispose();
            _toolBelt = null;
        }
    }
}
