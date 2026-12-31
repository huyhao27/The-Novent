using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    /// <summary>Objective and milestones, species, recipes, how to play.</summary>
    public sealed class NotebookPresenter : ScreenPresenter
    {
        private const string Goals = "goals";
        private const string Creatures = "creatures";
        private const string Recipes = "recipes";
        private const string Help = "help";
        private const string Now = "now";
        private const string TikkoDrawing = "tikko-drawing";

        private static readonly string[] s_helpPages = { "fly", "tools", "home" };

        private readonly IStory _story;
        private readonly IStation _station;
        private readonly IStorage _storage;
        private readonly IContentDatabase _content;
        private readonly ItemPicker _picker = new();
        private string _tab = Goals;

        public NotebookPresenter(
            UiText text, IScreenHost host, IStory story, IStation station, IStorage storage, IContentDatabase content)
            : base(text, host)
        {
            _story = story;
            _station = station;
            _storage = storage;
            _content = content;
        }

        public override void Reset()
        {
            SelectTab(Goals);
        }

        public override void SelectTab(string id)
        {
            _tab = id;
            _picker.Clear();
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel { Title = Text.Get("ui.notebook.title") };
            AddTab(model, Goals, true);
            AddTab(model, Creatures, _storage.Specimens.Count > 0);
            AddTab(model, Recipes, _station.IsWorking(GameIds.RoomWorkshop));
            AddTab(model, Help, true);
            switch (_tab)
            {
                case Creatures:
                    BuildCreatures(model);
                    break;
                case Recipes:
                    BuildRecipes(model);
                    break;
                case Help:
                    BuildHelp(model);
                    break;
                default:
                    BuildGoals(model);
                    break;
            }
            return model;
        }

        private void AddTab(ScreenModel model, string id, bool isKnown)
        {
            if (isKnown)
            {
                model.Tabs.Add(new ItemModel { Id = id, Title = Text.Get("ui.notebook.tab." + id), IsSelected = id == _tab });
            }
            else if (_tab == id)
            {
                _tab = Goals;
            }
        }

        private void BuildGoals(ScreenModel model)
        {
            model.Items.Add(new ItemModel { Id = Now, Title = Text.Get("ui.notebook.now"), Mark = ItemMark.Pin });
            foreach (var milestone in _content.Milestones.All)
            {
                if (_story.HasReached(milestone.Id))
                {
                    model.Items.Add(new ItemModel
                    {
                        Id = milestone.Id, Title = Text.Get("milestone." + milestone.Id), Mark = ItemMark.Enough
                    });
                }
            }
            if (_story.HasFlag(StoryFlags.TikkoDrawing))
            {
                model.Items.Add(new ItemModel { Id = TikkoDrawing, Title = Text.Get("ui.notebook.tikko-drawing") });
            }
            var selected = _picker.Mark(model.Items);
            model.DetailTitle = selected.Title;
            model.DetailBody = selected.Id switch
            {
                Now => Text.Get(_story.Objective),
                TikkoDrawing => _story.HasReached(GameIds.MilestoneLinh) ? Text.Get("ui.notebook.tikko-note") : null,
                _ => Text.Get("ui.notebook.reached")
            };
            model.PictureId = selected.Id == TikkoDrawing ? "ILL_TikkoNote" : null;
        }

        private void BuildCreatures(ScreenModel model)
        {
            var species = new List<string>();
            foreach (var specimen in _storage.Specimens)
            {
                if (!species.Contains(specimen.SpeciesId))
                {
                    species.Add(specimen.SpeciesId);
                    model.Items.Add(new ItemModel
                    {
                        Id = specimen.SpeciesId,
                        IconId = SpecimenIcon.Of(specimen.SpeciesId, true),
                        Title = Text.Name(specimen.SpeciesId)
                    });
                }
            }
            var selected = _picker.Mark(model.Items);
            var count = 0;
            var best = 0;
            foreach (var specimen in _storage.Specimens)
            {
                if (specimen.SpeciesId == selected.Id)
                {
                    count++;
                    best = specimen.IsLive && specimen.Stars > best ? specimen.Stars : best;
                }
            }
            model.DetailIconId = selected.IconId;
            model.DetailTitle = selected.Title;
            model.DetailBody = Text.Get("ui.storage.have", count) + "\n"
                + (best > 0 ? Text.Get("ui.notebook.best", best) : Text.Get("ui.notebook.no-live"));
        }

        private void BuildRecipes(ScreenModel model)
        {
            foreach (var recipe in _content.Recipes.All)
            {
                if (recipe.IsWorkshopRecipe)
                {
                    model.Items.Add(new ItemModel
                    {
                        Id = recipe.Id, IconId = recipe.OutputId, Title = Text.Name(recipe.OutputId)
                    });
                }
            }
            var selected = _picker.Mark(model.Items);
            if (selected == null)
            {
                return;
            }
            model.DetailIconId = selected.IconId;
            model.DetailTitle = selected.Title;
            model.LinesTitle = Text.Get("ui.materials");
            MaterialLines.Add(model.Lines, Text, _storage, _content.Recipes.Get(selected.Id).Inputs, 1, false);
        }

        private void BuildHelp(ScreenModel model)
        {
            foreach (var page in s_helpPages)
            {
                model.Items.Add(new ItemModel { Id = page, Title = Text.Get("ui.help." + page) });
            }
            var selected = _picker.Mark(model.Items);
            model.DetailTitle = selected.Title;
            model.DetailBody = Text.Get("ui.help." + selected.Id + ".body");
        }
    }
}
