using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    /// <summary>One broken room: what it opens, what it costs, repair. The engine also says where its parts come from.</summary>
    public sealed class RepairPresenter : ScreenPresenter
    {
        private readonly IStation _station;
        private readonly IStorage _storage;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;

        public RepairPresenter(
            UiText text, IScreenHost host, IStation station, IStorage storage, IContentDatabase content, IRequestChannel requests)
            : base(text, host)
        {
            _station = station;
            _storage = storage;
            _content = content;
            _requests = requests;
        }

        public string RoomId { get; set; }

        public override ScreenModel Build()
        {
            var room = _content.Rooms.Get(RoomId);
            var isWorking = _station.IsWorking(RoomId);
            var model = new ScreenModel
            {
                Title = Text.Room(RoomId),
                PictureId = RoomId + (isWorking ? "/repaired" : "/broken"),
                DetailBody = Text.Get("ui.repair.unlocks", Text.Get(room.UnlocksKey))
            };
            if (isWorking)
            {
                model.Note = Text.Get("ui.repair.done");
                model.Primary = new ActionModel { Text = Text.Get("ui.continue"), Pressed = Host.Close };
                return model;
            }
            var isEngine = RoomId == GameIds.RoomEngine;
            model.LinesTitle = Text.Get("ui.materials");
            MaterialLines.Add(model.Lines, Text, _storage, _content.Recipes.Get(room.RepairRecipeId).Inputs, 1, false);
            if (isEngine)
            {
                foreach (var line in model.Lines)
                {
                    line.Subtitle = Text.Get(SourceOf(line.Id));
                }
            }
            var verdict = _station.CheckRepair(RoomId);
            model.Primary = new ActionModel
            {
                Text = Text.Get(isEngine ? "ui.repair.install" : "ui.repair.repair"),
                IsEnabled = verdict.IsOk,
                Reason = Text.Reason(verdict),
                Pressed = Repair
            };
            return model;
        }

        private void Repair()
        {
            _requests.Send(new RepairRoomRequest { RoomId = RoomId });
            // Solo and host: already done, so go straight back to the room. A guest sees it when the host answers.
            if (_station.IsWorking(RoomId))
            {
                Host.Close();
            }
        }

        private string SourceOf(string itemId)
        {
            return itemId switch
            {
                GameIds.Valve => "ui.repair.from-shop",
                GameIds.BossCore => "ui.repair.from-boss",
                _ => IsMadeInWorkshop(itemId) ? "ui.repair.from-workshop" : "ui.repair.from-field"
            };
        }

        private bool IsMadeInWorkshop(string itemId)
        {
            foreach (var recipe in _content.Recipes.All)
            {
                if (recipe.OutputId == itemId && recipe.IsWorkshopRecipe)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
