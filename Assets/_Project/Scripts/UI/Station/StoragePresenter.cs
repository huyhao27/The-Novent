using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;
using UnityEngine;

namespace Novent.UI.Station
{
    /// <summary>What the crew owns, by group, and what each thing is good for.</summary>
    public sealed class StoragePresenter : ScreenPresenter
    {
        private const int MaxUses = 4;
        private const string All = "all";
        private const string Materials = "materials";
        private const string Parts = "parts";
        private const string Live = "live";
        private const string Dead = "dead";
        private const string Supplies = "supplies";

        private static readonly string[] s_groups = { All, Materials, Parts, Live, Dead, Supplies };

        private readonly IStorage _storage;
        private readonly IContentDatabase _content;
        private readonly ItemPicker _picker = new();
        private readonly List<Entry> _entries = new();
        private string _group = All;

        public StoragePresenter(UiText text, IScreenHost host, IStorage storage, IContentDatabase content)
            : base(text, host)
        {
            _storage = storage;
            _content = content;
        }

        public override void Reset()
        {
            _group = All;
            _picker.Clear();
        }

        public override void SelectTab(string id)
        {
            _group = id;
            _picker.Clear();
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        public override ScreenModel Build()
        {
            Collect();
            var model = new ScreenModel
            {
                Title = Text.Get("ui.storage.title"),
                Tally = Text.Tally(_storage.Tally),
                EmptyText = Text.Get("ui.storage.empty")
            };
            if (!HasGroup(_group))
            {
                _group = All;
            }
            foreach (var group in s_groups)
            {
                if (group == All || HasGroup(group))
                {
                    model.Tabs.Add(new ItemModel
                    {
                        Id = group, Title = Text.Get("ui.storage.group." + group), IsSelected = group == _group
                    });
                }
            }
            foreach (var entry in _entries)
            {
                if (_group == All || entry.Group == _group)
                {
                    model.Items.Add(entry.Model);
                }
            }
            var selected = _picker.Mark(model.Items);
            if (selected != null)
            {
                Describe(model, _entries.Find(entry => entry.Model == selected));
            }
            return model;
        }

        private void Describe(ScreenModel model, Entry entry)
        {
            model.DetailIconId = entry.Model.IconId;
            model.DetailTitle = entry.Model.Title;
            var body = Text.Get("ui.storage.have", entry.Count);
            if (entry.MaxGrams > 0)
            {
                body += "\n" + (entry.MinGrams == entry.MaxGrams
                    ? Text.Get("ui.storage.unit-weight", Text.Weight(entry.MinGrams))
                    : Text.Get("ui.storage.weight-range", Text.Kilograms(entry.MinGrams), Text.Kilograms(entry.MaxGrams)));
            }
            model.DetailBody = body;
            model.LinesTitle = Text.Get("ui.storage.uses");
            AddUses(model.Lines, entry);
            if (model.Lines.Count == 0)
            {
                model.Lines.Add(new ItemModel { Title = Text.Get("ui.storage.no-uses") });
            }
        }

        private void AddUses(List<ItemModel> lines, Entry entry)
        {
            var isSpecimen = entry.Group is Live or Dead;
            string specialOrder = null;
            foreach (var recipe in _content.Recipes.All)
            {
                if (lines.Count == MaxUses)
                {
                    return;
                }
                if (!Needs(recipe, entry.ContentId))
                {
                    continue;
                }
                if (VipOrder.IsSpecialRecipe(recipe.Id))
                {
                    if (!isSpecimen || VipOrder.AcceptsQuality(recipe.Id, Mathf.Max(0, entry.Model.Stars)))
                    {
                        specialOrder = recipe.Id;
                    }
                    continue;
                }
                var use = Describe(recipe);
                if (use != null && !lines.Exists(line => line.Title == use))
                {
                    lines.Add(new ItemModel { Id = recipe.Id, Title = use });
                }
            }
            // The web checks ordinary recipes by the full stack id, which includes the specimen's quality.
            if (specialOrder != null && (isSpecimen || lines.Count == 0))
            {
                lines.Clear();
                lines.Add(new ItemModel { Id = specialOrder, Title = Text.Get("ui.storage.use-special-order") });
            }
        }

        private string Describe(RecipeDef recipe)
        {
            foreach (var room in _content.Rooms.All)
            {
                if (room.RepairRecipeId == recipe.Id)
                {
                    return Text.Get("ui.storage.use-repair", Text.Room(room.Id));
                }
            }
            if (recipe.Use == "Upgrade")
            {
                return Text.Get("ui.storage.use-upgrade");
            }
            return string.IsNullOrEmpty(recipe.OutputId) ? null : Text.Name(recipe.OutputId);
        }

        private static bool Needs(RecipeDef recipe, string itemId)
        {
            foreach (var input in recipe.Inputs)
            {
                if (input.ItemId == itemId)
                {
                    return true;
                }
            }
            return false;
        }

        private bool HasGroup(string group)
        {
            return group == All || _entries.Exists(entry => entry.Group == group);
        }

        private void Collect()
        {
            _entries.Clear();
            foreach (var pair in _storage.Items)
            {
                if (pair.Value > 0)
                {
                    _entries.Add(ItemEntry(pair.Key, pair.Value));
                }
            }
            foreach (var specimen in _storage.Specimens)
            {
                AddSpecimen(specimen);
            }
            _entries.Sort((left, right) =>
            {
                var byName = UiText.Compare(left.Model.Title, right.Model.Title);
                return byName != 0 ? byName : right.Model.Stars.CompareTo(left.Model.Stars);
            });
        }

        private Entry ItemEntry(string itemId, int count)
        {
            var hasItem = _content.Items.TryGet(itemId, out var item);
            var grams = hasItem ? Mathf.RoundToInt(item.UnitWeightKg * 1000f) : 0;
            return new Entry
            {
                ContentId = itemId,
                Group = hasItem ? GroupOf(item.Category) : Supplies,
                Count = count,
                MinGrams = grams,
                MaxGrams = grams,
                Model = new ItemModel { Id = itemId, IconId = itemId, Title = Text.Name(itemId), Value = Text.Get("ui.count", count) }
            };
        }

        // Specimens of one species and quality are one line, though each has its own weight.
        private void AddSpecimen(in Specimen specimen)
        {
            var id = specimen.SpeciesId + ":" + (specimen.IsLive ? specimen.Stars : 0);
            var entry = _entries.Find(other => other.Model.Id == id);
            if (entry == null)
            {
                entry = new Entry
                {
                    ContentId = specimen.SpeciesId,
                    Group = specimen.IsLive ? Live : Dead,
                    MinGrams = specimen.WeightGrams,
                    Model = new ItemModel
                    {
                        Id = id,
                        IconId = SpecimenIcon.Of(specimen),
                        Title = Text.Name(specimen),
                        Stars = specimen.IsLive ? specimen.Stars : -1
                    }
                };
                _entries.Add(entry);
            }
            entry.Count++;
            entry.MinGrams = Mathf.Min(entry.MinGrams, specimen.WeightGrams);
            entry.MaxGrams = Mathf.Max(entry.MaxGrams, specimen.WeightGrams);
            entry.Model.Value = Text.Get("ui.count", entry.Count);
        }

        private static string GroupOf(string category)
        {
            return category switch
            {
                "RawMaterial" or "RefinedMaterial" or "BiologicalMaterial" => Materials,
                "Component" => Parts,
                _ => Supplies
            };
        }

        private sealed class Entry
        {
            public string ContentId;
            public string Group;
            public int Count;
            public int MinGrams;
            public int MaxGrams;
            public ItemModel Model;
        }
    }
}
