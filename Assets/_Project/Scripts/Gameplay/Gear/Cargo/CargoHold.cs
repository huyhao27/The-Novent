using System.IO;
using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Gear.Cargo
{
    /// <summary>One player's Cargo. Counted in whole grams, so many small items never drift off by a fraction.</summary>
    public sealed class CargoHold : ICargo
    {
        private readonly IContentDatabase _content;
        private readonly List<ItemAmount> _items = new();
        private readonly List<Specimen> _specimens = new();

        public CargoHold(IContentDatabase content, int capacityGrams, int bottles)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            CapacityGrams = capacityGrams;
            Bottles = bottles;
            Recount();
        }

        public int CapacityGrams { get; }
        public int UsedGrams { get; private set; }
        public IReadOnlyList<ItemAmount> Items => _items;
        public IReadOnlyList<Specimen> Specimens => _specimens;
        public int Bottles { get; private set; }

        private int FreeGrams => Math.Max(0, CapacityGrams - UsedGrams);

        public int FitCount(string itemId, int quantity)
        {
            if (quantity <= 0)
            {
                return 0;
            }
            var unit = ItemWeight.GramsOf(_content, itemId);
            return unit > 0 ? Math.Min(quantity, FreeGrams / unit) : quantity;
        }

        public bool Fits(in Specimen specimen)
        {
            return specimen.WeightGrams <= FreeGrams;
        }

        /// <summary>Adds as many units as fit and returns how many that was.</summary>
        public int Add(string itemId, int quantity)
        {
            var added = FitCount(itemId, quantity);
            if (added == 0)
            {
                return 0;
            }
            var index = IndexOf(itemId);
            if (index < 0)
            {
                _items.Add(new ItemAmount(itemId, added));
            }
            else
            {
                _items[index] = new ItemAmount(itemId, _items[index].Quantity + added);
            }
            Recount();
            return added;
        }

        public bool TryAdd(in Specimen specimen)
        {
            if (!Fits(specimen))
            {
                return false;
            }
            _specimens.Add(specimen);
            Recount();
            return true;
        }

        /// <summary>Takes up to quantity units out and returns how many there were.</summary>
        public int Take(string itemId, int quantity)
        {
            var index = IndexOf(itemId);
            if (index < 0 || quantity <= 0)
            {
                return 0;
            }
            var held = _items[index].Quantity;
            var taken = Math.Min(quantity, held);
            if (taken == held)
            {
                _items.RemoveAt(index);
            }
            else
            {
                _items[index] = new ItemAmount(itemId, held - taken);
            }
            Recount();
            return taken;
        }

        public bool TryTake(string specimenId, out Specimen specimen)
        {
            for (var i = 0; i < _specimens.Count; i++)
            {
                if (_specimens[i].Id == specimenId)
                {
                    specimen = _specimens[i];
                    _specimens.RemoveAt(i);
                    Recount();
                    return true;
                }
            }
            specimen = default;
            return false;
        }

        public bool TryUseBottle()
        {
            if (Bottles <= 0)
            {
                return false;
            }
            Bottles--;
            Recount();
            return true;
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(Bottles);
            writer.Write(_items.Count);
            foreach (var item in _items)
            {
                writer.Write(item.ItemId);
                writer.Write(item.Quantity);
            }

            writer.Write(_specimens.Count);
            foreach (var specimen in _specimens)
            {
                Write(writer, specimen);
            }
        }

        /// <summary>Client: holds exactly what the host says.</summary>
        public void Read(BinaryReader reader)
        {
            Bottles = reader.ReadInt32();
            _items.Clear();
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                _items.Add(new ItemAmount(reader.ReadString(), reader.ReadInt32()));
            }

            _specimens.Clear();
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                _specimens.Add(ReadSpecimen(reader));
            }

            Recount();
        }

        public static void Write(BinaryWriter writer, in Specimen specimen)
        {
            writer.Write(specimen.Id);
            writer.Write(specimen.SpeciesId);
            writer.Write(specimen.WeightGrams);
            writer.Write(specimen.IsLive);
            writer.Write(specimen.Stars);
        }

        public static Specimen ReadSpecimen(BinaryReader reader)
        {
            return new Specimen
            {
                Id = reader.ReadString(),
                SpeciesId = reader.ReadString(),
                WeightGrams = reader.ReadInt32(),
                IsLive = reader.ReadBoolean(),
                Stars = reader.ReadInt32()
            };
        }

        private int IndexOf(string itemId)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].ItemId == itemId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void Recount()
        {
            var grams = Bottles > 0 ? ItemWeight.GramsOf(_content, GameIds.OxygenBottle) * Bottles : 0;
            for (var i = 0; i < _items.Count; i++)
            {
                grams += ItemWeight.GramsOf(_content, _items[i].ItemId) * _items[i].Quantity;
            }
            for (var i = 0; i < _specimens.Count; i++)
            {
                grams += _specimens[i].WeightGrams;
            }
            UsedGrams = grams;
        }
    }
}
