using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Shop
{
    /// <summary>
    /// Linh's orders. Fixed prices, stock per day for the whole crew, no random offers: the valve the
    /// engine needs is on sale every day once the first order was delivered.
    /// </summary>
    public sealed class ShopService : IShop, IDisposable
    {
        private const int Unlimited = -1;

        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IStorageAuthority _storage;
        private readonly IStation _station;
        private readonly IStationAccess _access;
        private readonly IStory _story;
        private bool? _expandedOffers;
        private readonly Dictionary<string, ShopPurchase> _purchases = new();
        private readonly List<ShopEntryDef> _allOffers = new();
        private readonly List<ShopEntryDef> _earlyOffers = new();

        public ShopService(
            IContentDatabase content,
            IRequestChannel requests,
            IStorageAuthority storage,
            IStation station,
            IStationAccess access,
            IStory story)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _story = story ?? throw new ArgumentNullException(nameof(story));

            foreach (var entry in content.ShopEntries.All)
            {
                if (!entry.NeedsFirstOrder)
                {
                    _earlyOffers.Add(entry);
                    _allOffers.Add(entry);
                }
            }
            // What the chapter needs goes on top of the list.
            var top = 0;
            foreach (var entry in content.ShopEntries.All)
            {
                if (entry.NeedsFirstOrder)
                {
                    _allOffers.Insert(top++, entry);
                }
            }

            _requests.Register<BuyRequest>(HandleBuy);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
        }

        public IReadOnlyList<ShopEntryDef> Offers
            => HasExpandedOffers ? _allOffers : _earlyOffers;

        private bool HasExpandedOffers => _expandedOffers ?? _story.HasReached(GameIds.MilestoneFirstOrder);

        public int Remaining(string entryId)
        {
            var entry = _content.ShopEntries.Get(entryId);
            _purchases.TryGetValue(entryId, out var bought);
            var left = Unlimited;
            if (entry.DailyLimit > 0)
            {
                left = Math.Max(0, entry.DailyLimit - bought.Today);
            }
            if (entry.LifetimeLimit > 0)
            {
                var lifetimeLeft = Math.Max(0, entry.LifetimeLimit - bought.Total);
                left = left == Unlimited ? lifetimeLeft : Math.Min(left, lifetimeLeft);
            }
            return left;
        }

        public Verdict CheckBuy(string entryId)
        {
            return CheckBuy(entryId, _access.CheckInside());
        }

        private Verdict CheckBuy(string entryId, Verdict access)
        {
            if (!access.IsOk)
            {
                return access;
            }
            if (!_station.IsWorking(GameIds.RoomComms))
            {
                return Verdict.No("shop.broken");
            }
            if (entryId == null || !_content.ShopEntries.TryGet(entryId, out var entry))
            {
                return Verdict.No("shop.unknown");
            }
            if (entry.NeedsFirstOrder && !HasExpandedOffers)
            {
                return Verdict.No("shop.after-first-order");
            }
            _purchases.TryGetValue(entryId, out var bought);
            if (entry.LifetimeLimit > 0 && bought.Total >= entry.LifetimeLimit)
            {
                return Verdict.No("shop.already-bought");
            }
            if (Remaining(entryId) == 0)
            {
                return Verdict.No("shop.sold-out");
            }
            return _storage.Tally < entry.Price ? Verdict.No("storage.need-tally", entry.Price) : Verdict.Ok;
        }

        public ShopSaveData Capture()
        {
            return new ShopSaveData { Purchases = new List<ShopPurchase>(_purchases.Values) };
        }

        /// <param name="data">Null for a new world: nothing bought yet.</param>
        public void Restore(ShopSaveData data)
        {
            _expandedOffers = null;
            _purchases.Clear();
            if (data == null)
            {
                return;
            }
            foreach (var purchase in data.Purchases)
            {
                _purchases[purchase.EntryId] = purchase;
            }
        }

        public ShopSnapshot CaptureSnapshot()
        {
            return new ShopSnapshot { Stock = Capture(), HasExpandedOffers = HasExpandedOffers };
        }

        public void ApplySnapshot(ShopSnapshot snapshot)
        {
            Restore(snapshot?.Stock);
            _expandedOffers = snapshot?.HasExpandedOffers;
        }

        public void Dispose()
        {
            _requests.Unregister<BuyRequest>(HandleBuy);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
        }

        private void HandleBuy(PlayerId sender, BuyRequest request)
        {
            if (!StationDenial.IsAllowed(sender, CheckBuy(request.EntryId, _access.CheckInside(sender, GameIds.RoomComms))))
            {
                return;
            }
            var entry = _content.ShopEntries.Get(request.EntryId);
            _purchases.TryGetValue(entry.Id, out var bought);
            if (!_storage.TryExchange(Array.Empty<ItemAmount>(), entry.Price, new ItemAmount(entry.ItemId, entry.Quantity),
                commit: () => _purchases[entry.Id] = new ShopPurchase
                {
                    EntryId = entry.Id,
                    Today = bought.Today + 1,
                    Total = bought.Total + 1
                }))
            {
                StationDenial.IsAllowed(sender, Verdict.No("storage.not-enough"));
                return;
            }
            EventBus<ItemBoughtEvent>.Publish(new ItemBoughtEvent(entry.Id));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            if (_expandedOffers.HasValue)
            {
                return;
            }
            foreach (var entryId in new List<string>(_purchases.Keys))
            {
                var purchase = _purchases[entryId];
                purchase.Today = 0;
                _purchases[entryId] = purchase;
            }
        }
    }
}
