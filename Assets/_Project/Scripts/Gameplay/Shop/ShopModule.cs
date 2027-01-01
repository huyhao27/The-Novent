using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Shop
{
    /// <summary>Registers the shop and its daily stock.</summary>
    [Serializable]
    public sealed class ShopModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IRequestChannel), typeof(SaveService), typeof(IStorageAuthority),
            typeof(IStation), typeof(IStationAccess), typeof(IStory)
        };

        [NonSerialized] private ShopService _shop;
        [NonSerialized] private WorldSection<ShopSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _shop = new ShopService(
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>(),
                Services.Get<IStorageAuthority>(),
                Services.Get<IStation>(),
                Services.Get<IStationAccess>(),
                Services.Get<IStory>());
            _section = new WorldSection<ShopSaveData>(
                Services.Get<SaveService>(), ShopSaveData.Key, _shop.Capture, _shop.Restore);
            Services.Register<IShop>(_shop);
            Services.Register(StationStateSection<IShop>.Create(_shop.CaptureSnapshot, _shop.ApplySnapshot));
        }

        public void Uninstall()
        {
            Services.Unregister<StationStateSection<IShop>>();
            Services.Unregister<IShop>();
            _section?.Dispose();
            _section = null;
            _shop?.Dispose();
            _shop = null;
        }
    }
}
