using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>Saved worlds, newest first: play alone or open to friends, or delete.</summary>
    public sealed class WorldsPresenter : ScreenPresenter
    {
        private readonly IWorldLibrary _worlds;
        private readonly WorldStarter _starter;
        private readonly ItemPicker _picker = new();
        private PlayMode _mode;
        private bool _hasFailed;

        public WorldsPresenter(UiText text, IScreenHost host, IWorldLibrary worlds, WorldStarter starter)
            : base(text, host)
        {
            _worlds = worlds;
            _starter = starter;
        }

        public override void Reset()
        {
            _mode = PlayMode.Alone;
            _hasFailed = false;
            _picker.Clear();
        }

        public override void SelectTab(string id)
        {
            _mode = PlayModeTabs.Read(id);
        }

        public override void Select(string id)
        {
            _hasFailed &= !_picker.Select(id);
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel { Title = Text.Get("ui.worlds.title"), EmptyText = Text.Get("ui.worlds.empty") };
            PlayModeTabs.Add(model.Tabs, Text, _mode);
            foreach (var world in _worlds.List())
            {
                model.Items.Add(new ItemModel
                {
                    Id = world.Name, Title = world.Name,
                    Subtitle = _worlds.IsFromNewerGame(world.Name) ? Text.Get("ui.worlds.newer")
                        : Text.Get("ui.worlds.saved", MainMenuPresenter.SavedAt(world))
                });
            }
            var selected = _picker.Mark(model.Items);
            if (selected == null)
            {
                return model;
            }
            var isNewer = _worlds.IsFromNewerGame(selected.Id);
            model.Note = isNewer ? Text.Get("ui.worlds.newer") : _hasFailed ? Text.Get("ui.worlds.unreadable") : null;
            model.Primary = new ActionModel { Text = Text.Get("ui.worlds.play"), Pressed = () => Play(selected.Id) };
            model.Extra = new ActionModel
            {
                Text = Text.Get("ui.worlds.delete"), IsDangerous = true, Pressed = () => AskToDelete(selected.Id)
            };
            return model;
        }

        private void Play(string name)
        {
            _hasFailed = !_starter.TryContinue(name, _mode);
            if (!_hasFailed)
            {
                Host.Open(ScreenId.Loading);
            }
        }

        private void AskToDelete(string name)
        {
            Host.Confirm(new ConfirmModel
            {
                Title = Text.Get("ui.worlds.delete-title", name),
                Body = Text.Get("ui.worlds.delete-body"),
                AcceptText = Text.Get("ui.worlds.delete"),
                IsDangerous = true,
                Accepted = () =>
                {
                    _worlds.Delete(name);
                    _picker.Clear();
                    Host.Refresh();
                }
            });
        }
    }
}
