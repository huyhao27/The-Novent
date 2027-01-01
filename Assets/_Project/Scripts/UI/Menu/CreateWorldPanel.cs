using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;
using Novent.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    public sealed class CreateWorldPanel : Panel
    {
        private readonly MenuButton[] _cards = new MenuButton[CharacterRoster.Count];
        private readonly CharacterPoster[] _posters = new CharacterPoster[CharacterRoster.Count];
        private readonly CharacterPoster[] _borders = new CharacterPoster[CharacterRoster.Count];
        private readonly List<ItemModel> _modes = new();
        private readonly List<(Image Plate, TextMeshProUGUI Label)> _modeLooks = new();
        private readonly List<MenuButton> _modeButtons = new();
        private PlayMode _mode;
        private MenuCanvas _canvas;
        private UiText _text;
        private UiSettings _settings;
        private IWorldLibrary _worlds;
        private WorldStarter _starter;
        private TextMeshProUGUI _error;
        private int _selected;
        private float _selectionAge;
        private bool _isStarting;

        protected override GameObject DefaultSelection => _cards[_selected].gameObject;

        public static Rect CardBounds(int index, bool isSelected)
        {
            const float width = (1780f - 24f * (CharacterRoster.Count - 1)) / CharacterRoster.Count;
            return new Rect(70f + index * (width + 24f), isSelected ? 136f : 150f, width, 640f);
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _worlds ??= Services.Get<IWorldLibrary>();
            _starter ??= Services.Get<WorldStarter>();
            _settings ??= Services.Get<UiSettings>();
            if (_canvas == null)
            {
                Build();
            }
            _isStarting = false;
            _error.text = "";
            ChooseMode(PlayMode.Alone);
            Pick(CharacterRoster.IndexOf(_settings.LocalCharacterId));
            DrawCards(0, true);
        }

        private void Build()
        {
            _canvas = new MenuCanvas((RectTransform)transform, _settings, "MENU_Background", true);
            var frame = _canvas.Frame;
            _canvas.Label(frame, "Title", new Rect(480, 60, 960, 62), _text.Get("ui.create.title"), 43, TextAlignmentOptions.Center, true);
            for (var i = 0; i < _cards.Length; i++)
            {
                BuildCard(i);
            }
            _canvas.Label(frame, "Roster note", new Rect(520, 796, 880, 36), _text.Get("ui.character.same"), 23, TextAlignmentOptions.Center);
            BuildModes();
            var start = MakeButton("Start", new Rect(760, 900, 400, 66), _text.Get("ui.menu.start"), "ButtonPrimary_Normal", MenuCanvas.Accent, MenuCanvas.Ink);
            start.onClick.AddListener(Create);
            var back = CloseButton();
            back.onClick.AddListener(() => Panels.Close(this));
            UiSounds.MarkBack(back);
            _error = _canvas.Label(frame, "Error", new Rect(1180, 912, 640, 43), "", 24, TextAlignmentOptions.MidlineLeft);
            BuildHints(frame);
            for (var i = 0; i < _cards.Length; i++)
            {
                _cards[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? _cards[i - 1] : null,
                    selectOnRight = i + 1 < _cards.Length ? _cards[i + 1] : null,
                    selectOnDown = _modeButtons[0],
                    selectOnUp = back
                };
            }
            for (var i = 0; i < _modeButtons.Count; i++)
            {
                _modeButtons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? _modeButtons[i - 1] : null,
                    selectOnRight = i + 1 < _modeButtons.Count ? _modeButtons[i + 1] : null,
                    selectOnDown = start,
                    selectOnUp = _cards[0]
                };
            }
            start.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = _modeButtons[0] };
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = _cards[0] };
        }

        // Alone, online or LAN. Not in the web version, which has no co-op.
        private void BuildModes()
        {
            const float width = 250f;
            const float gap = 12f;
            PlayModeTabs.Add(_modes, _text, PlayMode.Alone);
            var left = (MenuCanvas.Width - _modes.Count * width - (_modes.Count - 1) * gap) / 2f;
            for (var i = 0; i < _modes.Count; i++)
            {
                var mode = PlayModeTabs.Read(_modes[i].Id);
                var bounds = new Rect(left + i * (width + gap), 838f, width, 46f);
                var rect = MenuCanvas.Rect(_canvas.Frame, "Mode", bounds.x, bounds.y, bounds.width, bounds.height);
                var plate = MenuCanvas.Image(rect, "Background", new Rect(0, 0, width, bounds.height), null, Color.white);
                var label = _canvas.Label(rect, "Text", new Rect(0, 0, width, bounds.height), _modes[i].Title, 23, TextAlignmentOptions.Center, true);
                var button = MenuCanvas.Button(rect, plate);
                button.transition = Selectable.Transition.ColorTint;
                button.onClick.AddListener(() => ChooseMode(mode));
                _modeButtons.Add(button);
                _modeLooks.Add((plate, label));
            }
        }

        private void ChooseMode(PlayMode mode)
        {
            _mode = mode;
            for (var i = 0; i < _modes.Count; i++)
            {
                var isChosen = PlayModeTabs.Read(_modes[i].Id) == mode;
                _modeLooks[i].Plate.color = isChosen ? MenuCanvas.Paper : new Color32(43, 49, 97, 255);
                _modeLooks[i].Label.color = isChosen ? MenuCanvas.Ink : MenuCanvas.Paper;
            }
        }

        private void BuildHints(Transform frame)
        {
            MenuCanvas.Image(frame, "Footer divider", new Rect(0, 996, 1920, 2), null, new Color32(77, 87, 134, 255));
            KeyHint(frame, 120, 35, "←");
            KeyHint(frame, 166, 35, "→");
            KeyHint(frame, 312, 80, "Enter");
            _canvas.Label(frame, "Choose hint", new Rect(212, 1019, 95, 38), _text.Get("ui.create.choose"), 23, TextAlignmentOptions.MidlineLeft);
            _canvas.Label(frame, "Start hint", new Rect(402, 1019, 260, 38), _text.Get("ui.menu.start"), 23, TextAlignmentOptions.MidlineLeft);
        }

        private void KeyHint(Transform frame, float x, float width, string key)
        {
            var rect = new Rect(x, 1020, width, 36);
            var sprite = _canvas.Theme != null ? _canvas.Theme.Sprite(width > 40 ? "KeyCap_Long" : "KeyCap_Short") : null;
            MenuCanvas.Image(frame, "Keycap", rect, sprite, MenuCanvas.Paper);
            _canvas.Label(frame, "Key", rect, key, 20, TextAlignmentOptions.Center, true).color = MenuCanvas.Ink;
        }

        private void BuildCard(int index)
        {
            var bounds = CardBounds(index, false);
            var root = MenuCanvas.Rect(_canvas.Frame, "Character", bounds.x, bounds.y, bounds.width, bounds.height);
            var poster = root.gameObject.AddComponent<CharacterPoster>();
            poster.Bind(UiIcons.Find(_canvas.Theme, CharacterCards.Poster(index)), false);
            _posters[index] = poster;
            var button = MenuCanvas.Button(root, poster);
            button.Selected = () => Pick(index);
            button.onClick.AddListener(() => Pick(index));
            button.Submitted = Create;
            _cards[index] = button;

            var border = MenuCanvas.Rect(root, "Neon", 0, 0, bounds.width, bounds.height).gameObject.AddComponent<CharacterPoster>();
            border.Bind(null, true);
            _borders[index] = border;
            _canvas.Label(root, "Name", new Rect(4, 557, bounds.width - 8, 60), CharacterCards.Title(_text, index), 38, TextAlignmentOptions.Center, true);
            AddSign(root, index);
        }

        // Drawn, because the font has no such letters. The name moves left to keep the pair in the middle.
        private static void AddSign(RectTransform card, int index)
        {
            const float radius = 13f;
            const float gap = 12f;
            var name = card.Find("Name").GetComponent<TextMeshProUGUI>();
            var middle = card.rect.width / 2f;
            var width = name.preferredWidth;
            name.rectTransform.anchoredPosition += new Vector2(-(gap / 2f + radius), 0f);
            var (corners, turn) = CharacterCards.Sign(index);
            MenuSign.Add(card, "Sign", new Vector2(middle + width / 2f + gap / 2f, 587f), radius, corners, turn, 3f, MenuCanvas.Paper);
        }

        // The X of the other screens (UiPanelDraft.CornerClose): 94 u, its centre 58 u in from the corner.
        private MenuButton CloseButton()
        {
            var rect = MenuCanvas.Rect(_canvas.Frame, "Close", MenuCanvas.Width - 105f, 11f, 94f, 94f);
            var image = MenuCanvas.Image(rect, "Background", new Rect(0, 0, 94, 94), ThemeSprite("ButtonClose_Normal"), Color.white);
            var button = MenuCanvas.Button(rect, image);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = ThemeSprite("ButtonClose_Hover"),
                selectedSprite = ThemeSprite("ButtonClose_Hover"),
                pressedSprite = ThemeSprite("ButtonClose_Pressed")
            };
            return button;
        }

        private Sprite ThemeSprite(string name) => _canvas.Theme != null ? _canvas.Theme.Sprite(name) : null;

        private MenuButton MakeButton(string name, Rect bounds, string text, string spriteName, Color fill, Color ink)
        {
            var rect = MenuCanvas.Rect(_canvas.Frame, name, bounds.x, bounds.y, bounds.width, bounds.height);
            var sprite = _canvas.Theme != null ? _canvas.Theme.Sprite(spriteName) : null;
            var image = MenuCanvas.Image(rect, "Background", new Rect(0, 0, bounds.width, bounds.height), sprite, sprite != null ? Color.white : fill);
            if (sprite != null && sprite.border.sqrMagnitude > 0)
            {
                image.type = Image.Type.Sliced;
            }
            var label = _canvas.Label(rect, "Text", new Rect(0, 0, bounds.width, bounds.height), text, 31, TextAlignmentOptions.Center, true);
            label.color = ink;
            var button = MenuCanvas.Button(rect, image);
            button.transition = Selectable.Transition.ColorTint;
            return button;
        }

        private void Pick(int index)
        {
            _selected = index;
            _selectionAge = 0;
        }

        private void Create()
        {
            if (_isStarting)
            {
                return;
            }
            _isStarting = true;
            var name = WorldNameRules.Suggest(_worlds, _text.Get("ui.create.default-name"));
            var id = CharacterRoster.At(_selected);
            if (_starter.TryCreate(name, _mode, () => _settings.LocalCharacterId = id))
            {
                Panels.Open<LoadingPanel>();
                return;
            }
            _isStarting = false;
            _error.text = _text.Get("ui.create.failed");
        }

        private void Update()
        {
            if (IsOpen && Panels.Top == this)
            {
                _canvas.Fit();
                DrawCards(Time.unscaledDeltaTime, _settings.IsMotionReduced);
            }
        }

        private void DrawCards(float delta, bool isStill)
        {
            _selectionAge += delta;
            for (var i = 0; i < _cards.Length; i++)
            {
                var selected = i == _selected;
                var target = selected ? -136f : -150f;
                var rect = (RectTransform)_cards[i].transform;
                var position = rect.anchoredPosition;
                position.y = isStill ? target : Mathf.MoveTowards(position.y, target, delta * 70f);
                rect.anchoredPosition = position;
                var accent = CharacterRoster.AccentOf(CharacterRoster.At(i));
                _posters[i].SetLook(selected, accent, 0);
                _borders[i].SetLook(selected, accent, isStill ? 0.45f : CharacterPoster.Pulse(_selectionAge));
            }
        }
    }
}
