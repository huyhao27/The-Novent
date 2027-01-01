using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.UI.Screens;
using UnityEngine;

namespace Novent.UI.Trips
{
    /// <summary>What a trip brought home, or lost; after running out of Oxy it first asks for the one thing to keep.</summary>
    public sealed class TripReportPresenter : ScreenPresenter
    {
        private readonly IExpedition _expedition;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly KeepSuggestion _suggestion;
        private readonly ItemPicker _picker = new();

        public TripReportPresenter(
            UiText text, IScreenHost host, IExpedition expedition, IContentDatabase content, IRequestChannel requests)
            : base(text, host)
        {
            _expedition = expedition;
            _content = content;
            _requests = requests;
            _suggestion = new KeepSuggestion(content);
        }

        public override void Reset()
        {
            _picker.Clear();
        }

        public override void Select(string id)
        {
            if (!IsQuestItem(id))
            {
                _picker.Select(id);
            }
        }

        public override ScreenModel Build()
        {
            var result = _expedition.PendingCrewChoice ?? _expedition.LastResult;
            if (result == null)
            {
                return new ScreenModel { Title = Text.Get("ui.trip.returned"), Primary = Continue() };
            }
            var isLost = result.Outcome != TripOutcome.Returned;
            var model = new ScreenModel
            {
                Title = Text.Get(TitleOf(result.Outcome)),
                DetailBody = Text.Get(isLost ? "ui.trip.lost-weight" : "ui.trip.home-weight", Text.Weight(TotalGrams(result))),
                EmptyText = Text.Get(isLost ? "ui.trip.nothing-lost" : "ui.trip.empty")
            };
            if (result.HasRescued)
            {
                model.EmptyText = Text.Get("ui.trip.rescued");
                model.Subtitle = model.EmptyText;
            }
            AddItems(model.Items, result);
            if (result.IsAwaitingChoice && model.Items.Count > 0)
            {
                AskWhatToKeep(model, result);
                return model;
            }
            if (isLost)
            {
                MarkKept(model.Items, result);
                model.Note = Text.Get("ui.trip.fail-note");
                model.Subtitle = Text.Get("ui.trip.quest-safe");
            }
            model.Primary = Continue();
            return model;
        }

        private void AskWhatToKeep(ScreenModel model, TripResult result)
        {
            if (_picker.Id == null)
            {
                _picker.Select(_suggestion.Best(result));
            }
            var selected = _picker.Mark(model.Items);
            foreach (var item in model.Items)
            {
                var isKept = item == selected || IsQuestItem(item.Id);
                item.IsDimmed = !isKept;
                item.Mark = isKept ? ItemMark.Enough : ItemMark.Missing;
            }
            model.Subtitle = Text.Get("ui.trip.keep-title");
            model.CanClose = false;
            model.Primary = new ActionModel { Text = Text.Get("ui.trip.keep"), IsEnabled = selected != null, Pressed = () => Keep(result.TripIndex, selected.Id) };
        }

        private void Keep(int tripIndex, string id)
        {
            ItemIds.Read(id, out var itemId, out var specimenId);
            _requests.Send(new KeepItemRequest { TripIndex = tripIndex, ItemId = itemId, SpecimenId = specimenId });
        }

        private void MarkKept(List<ItemModel> items, TripResult result)
        {
            var kept = !string.IsNullOrEmpty(result.KeptSpecimenId) ? ItemIds.OfSpecimen(result.KeptSpecimenId)
                : !string.IsNullOrEmpty(result.KeptItemId) ? ItemIds.OfItem(result.KeptItemId) : null;
            foreach (var item in items)
            {
                var isKept = item.Id == kept || IsQuestItem(item.Id);
                item.IsDimmed = !isKept;
                item.Mark = isKept ? ItemMark.Enough : ItemMark.Missing;
            }
        }

        private bool IsQuestItem(string id)
        {
            ItemIds.Read(id, out var itemId, out _);
            return itemId != null && _content.Items.TryGet(itemId, out var item) && item.IsQuestItem;
        }

        private void AddItems(List<ItemModel> items, TripResult result)
        {
            foreach (var specimen in result.Specimens)
            {
                items.Add(new ItemModel
                {
                    Id = ItemIds.OfSpecimen(specimen.Id),
                    IconId = SpecimenIcon.Of(specimen),
                    Title = Text.Name(specimen),
                    Value = Text.Weight(specimen.WeightGrams),
                    Stars = specimen.IsLive ? specimen.Stars : -1
                });
            }
            foreach (var item in result.Items)
            {
                items.Add(new ItemModel
                {
                    Id = ItemIds.OfItem(item.ItemId),
                    IconId = item.ItemId,
                    Title = Text.Name(item.ItemId),
                    Value = Text.Get("ui.count", item.Quantity)
                });
            }
        }

        private int TotalGrams(TripResult result)
        {
            var grams = 0;
            foreach (var specimen in result.Specimens)
            {
                grams += specimen.WeightGrams;
            }
            foreach (var item in result.Items)
            {
                if (_content.Items.TryGet(item.ItemId, out var definition))
                {
                    grams += Mathf.RoundToInt(definition.UnitWeightKg * 1000f) * item.Quantity;
                }
            }
            return grams;
        }

        private ActionModel Continue()
        {
            return new ActionModel { Text = Text.Get("ui.continue"), Pressed = Host.Close };
        }

        private static string TitleOf(TripOutcome outcome)
        {
            return outcome switch
            {
                TripOutcome.OutOfOxygen => "ui.trip.out-of-oxygen",
                TripOutcome.Abandoned => "ui.trip.abandoned",
                _ => "ui.trip.returned"
            };
        }
    }
}
