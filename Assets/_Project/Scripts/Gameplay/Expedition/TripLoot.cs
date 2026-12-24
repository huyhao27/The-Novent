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
        public static void Record(TripResult result, ICargo cargo)
        {
            foreach (var item in cargo.Items)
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
            foreach (var caught in cargo.Specimens)
            {
                // Creature ids repeat from trip to trip, storage needs them unique.
                var specimen = caught;
                specimen.Id = $"{result.TripIndex}-{caught.Id}";
                result.Specimens.Add(specimen);
            }
        }

        public void StoreAll(TripResult result)
        {
            foreach (var item in result.Items)
            {
                Store(item);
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
        public void OfferChoice(TripResult result)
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
            if (choices > 1)
            {
                result.IsAwaitingChoice = true;
            }
            else if (choices == 1)
            {
                Keep(result, onlyItem, onlyItem == null ? result.Specimens[0].Id : null);
            }
        }

        public bool TryKeep(TripResult result, KeepItemRequest request)
        {
            var isSpecimen = !string.IsNullOrEmpty(request.SpecimenId);
            var isInCargo = isSpecimen
                ? result.Specimens.Exists(specimen => specimen.Id == request.SpecimenId)
                : CanKeep(request.ItemId) && result.Items.Exists(item => item.ItemId == request.ItemId);
            if (!result.IsAwaitingChoice || !isInCargo)
            {
                return false;
            }
            Keep(result, isSpecimen ? null : request.ItemId, isSpecimen ? request.SpecimenId : null);
            return true;
        }

        private void Keep(TripResult result, string itemId, string specimenId)
        {
            result.IsAwaitingChoice = false;
            result.KeptItemId = itemId;
            result.KeptSpecimenId = specimenId;
            if (itemId != null)
            {
                Store(new ItemAmount(itemId, 1));
            }
            else
            {
                _storage.AddSpecimen(result.Specimens.Find(specimen => specimen.Id == specimenId));
            }
        }

        private bool CanKeep(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && !(_content.Items.TryGet(itemId, out var item) && item.IsQuestItem);
        }

        private void Store(ItemAmount item)
        {
            if (item.ItemId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal))
            {
                _equipment.Grant(item.ItemId);
            }
            else
            {
                _storage.Add(item.ItemId, item.Quantity);
            }
        }
    }
}
