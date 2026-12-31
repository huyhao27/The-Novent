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
        private const string Quit = "quit";

        private readonly IWorldLibrary _worlds;
        private readonly WorldStarter _starter;
        private readonly Func<WorldInfo, WorldSummaryData> _readSummary;
        private readonly Action _quit;
        private bool _hasFailed;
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
            _hasFailed = false;
            _summarySlot = null;
        }

        public override ScreenModel Build()
        {
            var worlds = _worlds.List();
            var model = new ScreenModel
            {
                PictureId = "ILL_TitleScreen",
                Subtitle = Text.Get("ui.menu.intro"),
                Note = _hasFailed ? Unreadable(worlds[0].Name) : null
            };
            if (worlds.Count > 0)
            {
                model.Items.Add(ContinueCard(worlds[0]));
            }
            Add(model, New);
            if (worlds.Count > 0)
            {
                Add(model, Worlds);
            }
            Add(model, Join);
            Add(model, How);
            Add(model, Settings);
            Add(model, Quit);
            model.Items[0].IsSelected = true;
            return model;
        }

        public override void Activate(string id)
        {
            switch (id)
            {
                case Continue:
                    if (_starter.TryContinue(_worlds.List()[0].Name, PlayMode.Alone))
                    {
                        Host.Open(ScreenId.Loading);
                    }
                    else
                    {
                        _hasFailed = true;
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
                case Quit:
                    _quit();
                    break;
            }
        }

        private string Unreadable(string world)
        {
            return Text.Get(_worlds.IsFromNewerGame(world) ? "ui.worlds.newer" : "ui.worlds.unreadable");
        }

        internal static string SavedAt(WorldInfo world)
        {
            return new DateTime(world.LastSavedUtcTicks, DateTimeKind.Utc)
                .ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private ItemModel ContinueCard(WorldInfo world)
        {
            // Every focus change rebuilds the menu; the world's file is only read when the world is another one.
            if (_summarySlot != world.Slot || _summaryTicks != world.LastSavedUtcTicks)
            {
                _summary = _readSummary(world);
                _summarySlot = world.Slot;
                _summaryTicks = world.LastSavedUtcTicks;
            }
            var hasDay = _summary != null && _summary.day > 0;
            var phase = hasDay ? Text.Get("daycycle.phase." + _summary.phase) : null;
            var warning = _summary == null ? Unreadable(world.Name)
                : hasDay && _summary.isTripRunning ? Text.Get("ui.menu.trip-lost", phase)
                : null;
            return new ItemModel
            {
                Id = Continue,
                Title = Text.Get("ui.menu." + Continue),
                Subtitle = hasDay
                    ? Text.Get("ui.menu.summary", world.Name, Text.Get("ui.day-phase", _summary.day, phase), _summary.chapter)
                    : Text.Get("ui.menu.last-save", world.Name, SavedAt(world)),
                Value = warning,
                Mark = warning != null ? ItemMark.Warning : ItemMark.None
            };
        }

        private void Add(ScreenModel model, string id)
        {
            model.Items.Add(new ItemModel { Id = id, Title = Text.Get("ui.menu." + id) });
        }
    }
}
