using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    /// <summary>Name a new world, choose who to be and who can join.</summary>
    public sealed class CreateWorldPanel : Panel
    {
        [SerializeField] private TMP_InputField _name;
        [SerializeField] private UiItemList _modes;
        [SerializeField] private UiItemList _characters;
        [SerializeField] private ThemedText _error;
        [SerializeField] private Button _create;
        [SerializeField] private Button _back;

        private readonly List<ItemModel> _tabs = new();
        private UiText _text;
        private IWorldLibrary _worlds;
        private WorldStarter _starter;
        private CharacterPicker _character;
        private PlayMode _mode;

        private void Awake()
        {
            _name.onValueChanged.AddListener(_ => ShowProblem());
            _create.onClick.AddListener(Create);
            _back.onClick.AddListener(() => Panels.Close(this));
            _modes.Clicked += HandleModeClicked;
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _worlds ??= Services.Get<IWorldLibrary>();
            _starter ??= Services.Get<WorldStarter>();
            _character ??= new CharacterPicker(_characters, Services.Get<UiSettings>(), _text);
            _character.Begin();
            _mode = PlayMode.Alone;
            _name.text = WorldNameRules.Suggest(_worlds, _text.Get("ui.create.default-name"));
            ShowModes();
            ShowProblem();
        }

        private void HandleModeClicked(UiItem item)
        {
            _mode = PlayModeTabs.Read(item.Model.Id);
            ShowModes();
        }

        private void ShowModes()
        {
            _tabs.Clear();
            PlayModeTabs.Add(_tabs, _text, _mode);
            _modes.Bind(_tabs);
        }

        private void ShowProblem()
        {
            if (_worlds == null)
            {
                return;
            }
            var verdict = WorldNameRules.Check(_worlds, _name.text);
            _error.SetOrHide(_text.Reason(verdict));
            _create.interactable = verdict.IsOk;
        }

        private void Create()
        {
            if (_starter.TryCreate(_name.text, _mode))
            {
                _character.Keep();
                Panels.Open<LoadingPanel>();
                return;
            }
            ShowProblem();
        }
    }
}
