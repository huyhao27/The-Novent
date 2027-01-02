using System;
using System.Globalization;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class MainMenuPresenter : ScreenPresenter
    {
        private const string Continue = "continue";
        private const string New = "new";
        private const string Worlds = "worlds";
        private const string Join = "join";
        private const string How = "how";
        private const string Settings = "settings";
        private const string Credits = "credits";
        private const string Quit = "quit";

        private readonly IWorldLibrary _worlds;
        private readonly WorldStarter _starter;
        private readonly Func<WorldInfo, WorldSummaryData> _readSummary;
        private readonly Action _quit;
        private string _selected;
        private string _summarySlot;
        private long _summaryTicks;
        private WorldSummaryData _summary;

        /// <param name="readSummary">Null for a world whose file cannot be read.</param>
        public MainMenuPresenter(
            UiText text, IScreenHost host, IWorldLibrary worlds, WorldStarter starter,
            Func<WorldInfo, WorldSummaryData> readSummary, Action quit)
            : base(text, host)
        {
            _worlds = worlds;
            _starter = starter;
            _readSummary = readSummary;
            _quit = quit;
        }

        public override void Reset()
        {
            _selected = null;
            _summarySlot = null;
        }

        public override ScreenModel Build()
        {
            var worlds = _worlds.List();
            var model = new ScreenModel { PictureId = "MENU_Background" };
            var world = worlds.Count == 0 ? null : worlds[0];
            if (world == null)
            {
                Add(model, New, "ui.menu.start", Text.Get("ui.menu.intro"));
            }
            else
            {
                ReadSummary(world);
                if (_summary != null)
                {
                    model.Items.Add(ContinueCard(world));
                }
                Add(model, New, "ui.menu.new", _summary == null ? Unreadable(world.Name) : null);
                Add(model, Worlds);
            }
            // Not in the web menu, which has one world and no co-op.
            Add(model, Join);
            Add(model, How);
            Add(model, Settings);
            Add(model, Credits, "ui.menu.credits");
            Add(model, Quit);
            var selected = model.Items.Find(item => item.Id == _selected) ?? model.Items[0];
            selected.IsSelected = true;
            return model;
        }

        public override void Select(string id)
        {
            _selected = id;
        }

        public override void Activate(string id)
        {
            switch (id)
            {
                case Continue:
                    var worlds = _worlds.List();
                    if (worlds.Count > 0 && _starter.TryContinue(worlds[0].Name, PlayMode.Alone))
                    {
                        Host.Open(ScreenId.Loading);
                    }
                    else
                    {
                        _summarySlot = null;
                        Host.Refresh();
                    }
                    break;
                case New:
                    Host.Open(ScreenId.CreateWorld);
                    break;
                case Worlds:
                    Host.Open(ScreenId.Worlds);
                    break;
                case Join:
                    Host.Open(ScreenId.JoinWorld);
                    break;
                case How:
                    Host.Open(ScreenId.HowToPlay);
                    break;
                case Settings:
                    Host.Open(ScreenId.Settings);
                    break;
                case Credits:
                    Host.Open(ScreenId.Credits);
                    break;
                case Quit:
                    Host.Confirm(new ConfirmModel
                    {
                        Title = Text.Get("ui.menu.quit-title"),
                        Body = Text.Get("ui.menu.quit-body"),
                        AcceptText = Text.Get("ui.menu.quit"),
                        Accepted = _quit
                    });
                    break;
            }
        }

        private string Unreadable(string world)
        {
            return Text.Get(_worlds.IsFromNewerGame(world) ? "ui.worlds.newer" : "ui.menu.damaged");
        }

        internal static string SavedAt(WorldInfo world)
        {
            return new DateTime(world.LastSavedUtcTicks, DateTimeKind.Utc)
                .ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private void ReadSummary(WorldInfo world)
        {
            // A refresh can reuse the summary until the file or its saved time changes.
            if (_summarySlot != world.Slot || _summaryTicks != world.LastSavedUtcTicks)
            {
                _summary = _readSummary(world);
                _summarySlot = world.Slot;
                _summaryTicks = world.LastSavedUtcTicks;
            }
        }

        private ItemModel ContinueCard(WorldInfo world)
        {
            var hasDay = _summary.day > 0;
            var phase = hasDay ? Text.Get("daycycle.phase." + _summary.phase) : null;
            var warning = hasDay && _summary.isTripRunning ? Text.Get("ui.menu.trip-lost", phase) : null;
            var summary = hasDay ? Text.Get("ui.menu.summary", world.Name, _summary.day, phase)
                : Text.Get("ui.menu.last-save", world.Name, SavedAt(world));
            return new ItemModel
            {
                Id = Continue,
                Title = Text.Get("ui.menu." + Continue),
                Subtitle = warning == null ? summary : null,
                Value = warning,
                Mark = warning != null ? ItemMark.Warning : ItemMark.None
            };
        }

        private void Add(ScreenModel model, string id, string titleKey = null, string subtitle = null)
        {
            model.Items.Add(new ItemModel { Id = id, Title = Text.Get(titleKey ?? "ui.menu." + id), Subtitle = subtitle });
        }
    }
}
