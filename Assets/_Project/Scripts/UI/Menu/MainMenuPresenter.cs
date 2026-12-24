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
        private const string Settings = "settings";
        private const string Quit = "quit";

        private readonly IWorldLibrary _worlds;
        private readonly WorldStarter _starter;
        private readonly Action _quit;
        private bool _hasFailed;

        public MainMenuPresenter(UiText text, IScreenHost host, IWorldLibrary worlds, WorldStarter starter, Action quit)
            : base(text, host)
        {
            _worlds = worlds;
            _starter = starter;
            _quit = quit;
        }

        public override void Reset()
        {
            _hasFailed = false;
        }

        public override ScreenModel Build()
        {
            var worlds = _worlds.List();
            var model = new ScreenModel
            {
                PictureId = "ILL_TitleScreen",
                Subtitle = Text.Get("ui.menu.intro"),
                LinesTitle = Text.Get("ui.menu.controls"),
                Note = Text.Get(_hasFailed ? "ui.worlds.unreadable" : "ui.menu.needs-keyboard")
            };
            if (worlds.Count > 0)
            {
                Add(model, Continue, Text.Get("ui.menu.last-save", worlds[0].Name, SavedAt(worlds[0])));
            }
            Add(model, New);
            if (worlds.Count > 0)
            {
                Add(model, Worlds);
            }
            Add(model, Join);
            Add(model, Settings);
            Add(model, Quit);
            model.Items[0].IsSelected = true;
            for (var i = 0; Text.Has("ui.menu.key." + i); i++)
            {
                model.Lines.Add(new ItemModel
                {
                    Id = i.ToString(),
                    Title = Text.Get("ui.menu.key." + i),
                    Value = Text.Get("ui.menu.key." + i + ".action")
                });
            }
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
                case Settings:
                    Host.Open(ScreenId.Settings);
                    break;
                case Quit:
                    _quit();
                    break;
            }
        }

        internal static string SavedAt(WorldInfo world)
        {
            return new DateTime(world.LastSavedUtcTicks, DateTimeKind.Utc)
                .ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private void Add(ScreenModel model, string id, string subtitle = null)
        {
            model.Items.Add(new ItemModel { Id = id, Title = Text.Get("ui.menu." + id), Subtitle = subtitle });
        }
    }
}
