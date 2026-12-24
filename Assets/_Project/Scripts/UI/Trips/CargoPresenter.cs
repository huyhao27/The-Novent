using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;
using UnityEngine;

namespace Novent.UI.Trips
{
    /// <summary>
    /// The bag during a trip, easiest things to give up first: dead specimens, then the heaviest
    /// stacks, then what the current repair needs.
    /// </summary>
    public sealed class CargoPresenter : ScreenPresenter
    {
        private readonly IGear _gear;
        private readonly IExpedition _expedition;
        private readonly IFlyers _flyers;
        private readonly IStation _station;
        private readonly IStorage _storage;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly ItemPicker _picker = new();
        private readonly List<Entry> _entries = new();
        private int _count = 1;

        public CargoPresenter(
            UiText text,
            IScreenHost host,
            IGear gear,
            IExpedition expedition,
            IFlyers flyers,
            IStation station,
            IStorage storage,
            IContentDatabase content,
            IRequestChannel requests)
            : base(text, host)
        {
            _gear = gear;
            _expedition = expedition;
            _flyers = flyers;
            _station = station;
            _storage = storage;
            _content = content;
            _requests = requests;
        }

        public override void Reset()
        {
            _count = 1;
            _picker.Clear();
        }

        public override void Select(string id)
        {
            if (_picker.Select(id))
            {
                _count = 1;
            }
        }

        public override void Step(int delta)
        {
            _count += delta;
        }

        public override ScreenModel Build()
        {
            var cargo = _gear.Cargo;
            var model = new ScreenModel { Title = Text.Get("ui.cargo.title"), EmptyText = Text.Get("ui.cargo.empty") };
            if (cargo == null)
            {
                return model;
            }
            var free = cargo.CapacityGrams - cargo.UsedGrams;
            model.Subtitle = free > 0 ? Text.Get("ui.cargo.free", Text.Weight(free)) : Text.Get("ui.cargo.full");
            Collect(cargo);
            foreach (var entry in _entries)
            {
                model.Items.Add(entry.Model);
            }
            var selected = _picker.Mark(model.Items);
            if (selected != null)
            {
                Describe(model, _entries.Find(entry => entry.Model == selected), free);
            }
            return model;
        }

        private void Describe(ScreenModel model, Entry entry, int freeGrams)
        {
            _count = Math.Clamp(_count, 1, entry.Count);
            model.DetailTitle = entry.Model.Title;
            model.Note = Text.Get("ui.cargo.after-drop", Text.Weight(freeGrams + entry.UnitGrams * _count));
            if (entry.Count > 1)
            {
                model.Stepper = new StepperModel
                {
                    Label = Text.Get("ui.quantity"),
                    Value = Text.Get("ui.count", _count),
                    CanDecrease = _count > 1,
                    CanIncrease = _count < entry.Count
                };
            }
            var reason = BlockedReason();
            model.Primary = new ActionModel
            {
                Text = Text.Get("ui.cargo.drop"),
                IsEnabled = reason == null,
                Reason = reason,
                Pressed = () => Drop(entry.Model.Id)
            };
        }

        private string BlockedReason()
        {
            if (_expedition.Current == null)
            {
                return Text.Get("ui.cargo.trip-over");
            }
            return _flyers.Local != null && _flyers.Local.Oxygen <= 0f ? Text.Get("ui.cargo.suffocating") : null;
        }

        private void Drop(string id)
        {
            ItemIds.Read(id, out var itemId, out var specimenId);
            _requests.Send(new DropCargoRequest { ItemId = itemId, Quantity = itemId != null ? _count : 1, SpecimenId = specimenId });
            _count = 1;
        }

        private void Collect(ICargo cargo)
        {
            _entries.Clear();
            foreach (var specimen in cargo.Specimens)
            {
                _entries.Add(new Entry
                {
                    Rank = specimen.IsLive ? 1 : 0,
                    Count = 1,
                    UnitGrams = specimen.WeightGrams,
                    Model = new ItemModel
                    {
                        Id = ItemIds.OfSpecimen(specimen.Id),
                        IconId = SpecimenIcon.Of(specimen),
                        Title = Text.Name(specimen),
                        Value = Text.Weight(specimen.WeightGrams),
                        Stars = specimen.IsLive ? specimen.Stars : -1
                    }
                });
            }
            foreach (var item in cargo.Items)
            {
                _entries.Add(ItemEntry(item));
            }
            _entries.Sort((left, right) => left.Rank != right.Rank
                ? left.Rank.CompareTo(right.Rank)
                : right.TotalGrams.CompareTo(left.TotalGrams));
        }

        private Entry ItemEntry(ItemAmount item)
        {
            var hasItem = _content.Items.TryGet(item.ItemId, out var definition);
            var grams = hasItem ? Mathf.RoundToInt(definition.UnitWeightKg * 1000f) : 0;
            var need = NeededNow(item.ItemId);
            return new Entry
            {
                Rank = need > 0 || (hasItem && definition.IsQuestItem) ? 2 : 1,
                Count = item.Quantity,
                UnitGrams = grams,
                Model = new ItemModel
                {
                    Id = ItemIds.OfItem(item.ItemId),
                    IconId = item.ItemId,
                    Title = Text.Get("ui.amount", Text.Name(item.ItemId), item.Quantity),
                    Subtitle = need > 0
                        ? Text.Get("ui.cargo.needed", _storage.Count(item.ItemId) + item.Quantity, need)
                        : null,
                    Value = Text.Weight(grams * item.Quantity),
                    Mark = need > 0 ? ItemMark.Pin : ItemMark.None
                }
            };
        }

        // The first broken room whose repair is open to the crew is what they are collecting for.
        private int NeededNow(string itemId)
        {
            foreach (var room in _content.Rooms.All)
            {
                if (_station.IsWorking(room.Id) || !_content.Recipes.TryGet(room.RepairRecipeId, out var recipe))
                {
                    continue;
                }
                foreach (var input in recipe.Inputs)
                {
                    if (input.ItemId == itemId)
                    {
                        return input.Quantity;
                    }
                }
                return 0;
            }
            return 0;
        }

        private sealed class Entry
        {
            public int Rank;
            public int Count;
            public int UnitGrams;
            public ItemModel Model;

            public int TotalGrams => UnitGrams * Count;
        }
    }
}
