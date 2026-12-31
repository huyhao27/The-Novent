using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;
using Novent.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    public sealed class MainMenuPanel : ScreenPanel
    {
        private readonly List<MenuButton> _buttons = new();
        private readonly List<TextMeshProUGUI> _titles = new();
        private readonly List<TextMeshProUGUI> _details = new();
        private MainMenuPresenter _menu;
        private MenuCanvas _canvas;
        private MenuMotionView _motion;
        private RectTransform _selection;
        private Image _stroke;
        private ScreenModel _model;
        private int _selected;
        private UiSettings _settings;

        protected override GameObject DefaultSelection => _buttons[_selected].gameObject;

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            _menu = new MainMenuPresenter(
                text, this, Services.Get<IWorldLibrary>(), Services.Get<WorldStarter>(),
                Services.Get<WorldSummaries>().Read, Quit);
            return _menu;
        }

        protected override void Render(ScreenModel model)
        {
            _model = model;
            if (_canvas == null)
            {
                Build(model.PictureId);
            }
            for (var i = 0; i < model.Items.Count; i++)
            {
                var item = model.Items[i];
                if (i == _buttons.Count)
                {
                    AddButton(i);
                }
                var button = _buttons[i];
                button.gameObject.SetActive(true);
                var baseline = LayoutRow(i, item.Id == "quit");
                ((RectTransform)button.transform).anchoredPosition = new Vector2(250, -baseline);
                _titles[i].text = item.Title;
                _details[i].text = item.Value == null ? item.Subtitle : "⚠ " + item.Value;
                if (item.IsSelected)
                {
                    _selected = i;
                }
            }
            for (var i = 0; i < _buttons.Count; i++)
            {
                var count = model.Items.Count;
                _buttons[i].gameObject.SetActive(i < count);
                _buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? _buttons[i - 1] : null,
                    selectOnDown = i + 1 < count ? _buttons[i + 1] : null
                };
            }
            Select(_selected);
        }

        public static float LayoutRow(int index, bool isQuit)
        {
            return index == 0 ? 462f : 582f + (index - 1) * 58f + (isQuit ? 26f : 0f);
        }

        private void Build(string background)
        {
            var settings = Services.Get<UiSettings>();
            _canvas = new MenuCanvas((RectTransform)transform, settings, background, false);
            _motion = new MenuMotionView(_canvas.Art, UiIcons.Find(_canvas.Theme, "MENU_Motion_Sheet"));
            var frame = _canvas.Frame;
            if (_canvas.Logo != null)
            {
                var sprite = _canvas.Logo;
                var height = 560f * sprite.rect.height / sprite.rect.width;
                MenuCanvas.Image(frame, "Logo", new Rect(250, 305, 560, height), sprite, Color.white);
            }
            else
            {
                var logo = _canvas.Label(frame, "Logo", new Rect(250, 298, 560, 74), "THE NOVENT", 64, TextAlignmentOptions.MidlineLeft, true);
                logo.color = MenuCanvas.Accent;
            }
            MenuCanvas.Image(frame, "Divider", new Rect(223, 387, 617, 3), null, MenuCanvas.Paper);
            _selection = MenuCanvas.Rect(frame, "Selection", 250, 462, 520, 58);
            MenuCanvas.Image(_selection, "Sweep", new Rect(-63, 5, 420, 45), null, new Color32(54, 58, 104, 150));
            var arrow = _canvas.Label(_selection, "Arrow", new Rect(-41, 0, 38, 52), "▸", 34, TextAlignmentOptions.MidlineLeft);
            arrow.color = MenuCanvas.Accent;
            var stroke = UiIcons.Find(_canvas.Theme, "MENU_OrangeStroke");
            _stroke = MenuCanvas.Image(_selection, "Underline", new Rect(0, 47, 200, 18), stroke,
                stroke != null ? Color.white : MenuCanvas.Accent);
            _settings = settings;
        }

        private void AddButton(int index)
        {
            var row = MenuCanvas.Rect(_canvas.Frame, "Menu item", 250, 0, 520, index == 0 ? 92 : 58);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = MenuCanvas.Button(row, hit);
            button.FocusOnHover = true;
            button.Selected = () => Select(index);
            button.onClick.AddListener(() => _menu.Activate(_model.Items[index].Id));
            _buttons.Add(button);
            _titles.Add(_canvas.Label(row, "Title", new Rect(0, 0, 520, index == 0 ? 52 : 58), "",
                index == 0 ? 45 : 31, TextAlignmentOptions.MidlineLeft, index == 0));
            _details.Add(_canvas.Label(row, "Detail", new Rect(0, index == 0 ? 62 : 44, 750, 30), "",
                22, TextAlignmentOptions.MidlineLeft));
        }

        private void Select(int index)
        {
            _selected = index;
            _menu.Select(_model.Items[index].Id);
            for (var i = 0; i < _model.Items.Count; i++)
            {
                _titles[i].color = i == index ? MenuCanvas.Accent : MenuCanvas.Paper;
                _titles[i].fontStyle = i == index || i == 0 ? FontStyles.Bold : FontStyles.Normal;
            }
            _selection.anchoredPosition = ((RectTransform)_buttons[index].transform).anchoredPosition;
            var stroke = _stroke.rectTransform;
            stroke.sizeDelta = new Vector2(_titles[index].preferredWidth, _stroke.sprite != null ? 17 : 4);
            stroke.anchoredPosition = new Vector2(0, index == 0 ? -47 : -44);
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            _canvas.Fit();
            _motion.Draw(Time.unscaledDeltaTime, _settings.IsMotionReduced, Panels.Top == this);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
