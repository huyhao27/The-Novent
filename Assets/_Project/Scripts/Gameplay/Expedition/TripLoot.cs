using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Expedition
{
    /// <summary>What happens to Cargo when a trip ends: all of it home, one unit, or nothing.</summary>
    public sealed class TripLoot
    {
        private readonly IContentDatabase _content;
        private readonly IStorageAuthority _storage;
        private readonly IEquipmentAuthority _equipment;

        public TripLoot(IContentDatabase content, IStorageAuthority storage, IEquipmentAuthority equipment)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
        }

        /// <summary>Adds one player's Cargo to the report.</summary>
        public static void Record(TripResult result, ICargo cargo, bool includeBottles = false)
        {
            foreach (var item in cargo.Items)
            {
                RecordItem(result, item);
            }
            if (includeBottles && cargo.Bottles > 0)
            {
                RecordItem(result, new ItemAmount(GameIds.OxygenBottle, cargo.Bottles));
            }
            foreach (var caught in cargo.Specimens)
            {
                // Creature ids repeat from trip to trip, storage needs them unique.
                var specimen = caught;
                specimen.Id = $"{result.TripIndex}-{caught.Id}";
                result.Specimens.Add(specimen);
            }
        }

        private static void RecordItem(TripResult result, ItemAmount item)
        {
            var index = result.Items.FindIndex(known => known.ItemId == item.ItemId);
            if (index < 0)
            {
                result.Items.Add(item);
            }
            else
            {
                result.Items[index] = new ItemAmount(item.ItemId, result.Items[index].Quantity + item.Quantity);
            }
        }

        public void StoreAll(TripResult result, string profile = null)
        {
            foreach (var item in result.Items)
            {
                Store(item, profile);
            }
            foreach (var specimen in result.Specimens)
            {
                _storage.AddSpecimen(specimen);
            }
        }

        /// <summary>
        /// After running out of Oxy one unit of anything is kept. Quest items cannot be picked: they are
        /// back where they were found, so choosing one would only waste the choice.
        /// </summary>
        public void OfferChoice(TripResult result, bool requireSelection = false)
        {
            var choices = result.Specimens.Count;
            string onlyItem = null;
            foreach (var item in result.Items)
            {
                if (CanKeep(item.ItemId))
                {
                    choices++;
                    onlyItem = item.ItemId;
                }
            }
            if (choices > 1 || (choices == 1 && requireSelection))
            {
                result.IsAwaitingChoice = true;
            }
            else if (choices == 1)
            {
                Keep(result, onlyItem, onlyItem == null ? result.Specimens[0].Id : null);
                StoreKept(result);
            }
        }

        public bool TryKeep(TripResult result, KeepItemRequest request, bool store = true)
        {
            var isSpecimen = !string.IsNullOrEmpty(request.SpecimenId);
            var isInCargo = isSpecimen
                ? result.Specimens.Exists(specimen => specimen.Id == request.SpecimenId)
                : CanKeep(request.ItemId) && result.Items.Exists(item => item.ItemId == request.ItemId && item.Quantity > 0);
            if (!result.IsAwaitingChoice || !isInCargo)
            {
                return false;
            }
            Keep(result, isSpecimen ? null : request.ItemId, isSpecimen ? request.SpecimenId : null);
            if (store)
            {
                StoreKept(result);
            }
            return true;
        }

        public bool KeepBest(TripResult result)
        {
            if (!result.IsAwaitingChoice)
            {
                return false;
            }

            string itemId = null;
            string specimenId = null;
            var bestValue = 0m;
            foreach (var specimen in result.Specimens)
            {
                var value = specimen.IsLive ? 1000 + specimen.Stars : 1;
                if (value > bestValue)
                {
                    bestValue = value;
                    specimenId = specimen.Id;
                }
            }
            foreach (var item in result.Items)
            {
                if (item.Quantity <= 0 || !CanKeep(item.ItemId))
                {
                    continue;
                }
                var value = UnitPrice(item.ItemId);
                if (value > bestValue)
                {
                    bestValue = value;
                    itemId = item.ItemId;
                    specimenId = null;
                }
            }
            Keep(result, itemId, specimenId);
            return true;
        }

        private decimal UnitPrice(string itemId)
        {
            foreach (var entry in _content.ShopEntries.All)
            {
                if (entry.ItemId == itemId)
                {
                    return Math.Max(1m, (decimal)entry.Price / Math.Max(1, entry.Quantity));
                }
            }
            return 2m;
        }

        private static void Keep(TripResult result, string itemId, string specimenId)
        {
            result.IsAwaitingChoice = false;
            result.KeptItemId = itemId;
            result.KeptSpecimenId = specimenId;
        }

        public void StoreKept(TripResult result, string profile = null)
        {
            if (!string.IsNullOrEmpty(result.KeptItemId))
            {
                Store(new ItemAmount(result.KeptItemId, 1), profile);
            }
            else if (!string.IsNullOrEmpty(result.KeptSpecimenId))
            {
                _storage.AddSpecimen(result.Specimens.Find(specimen => specimen.Id == result.KeptSpecimenId));
            }
        }

        private bool CanKeep(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && !(_content.Items.TryGet(itemId, out var item) && item.IsQuestItem);
        }

        private void Store(ItemAmount item, string profile)
        {
            if (item.ItemId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal))
            {
                if (profile == null)
                {
                    _equipment.Grant(item.ItemId);
                }
                else
                {
                    _equipment.GrantForProfile(profile, item.ItemId);
                }
            }
            else
            {
                _storage.Add(item.ItemId, item.Quantity);
            }
        }
    }
}
