using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Menu.Opening;
using Novent.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    public sealed class HowToPlayPanel : ScreenPanel
    {
        private Button _replay;

        protected override GameObject DefaultSelection => _replay != null ? _replay.gameObject : base.DefaultSelection;

        protected override void OnOpened()
        {
            base.OnOpened();
            if (_replay != null)
            {
                return;
            }
            var rect = OpeningFilmPanel.Stretch(transform, "Replay opening film");
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
            rect.pivot = new Vector2(0.5f, 0);
            rect.anchoredPosition = new Vector2(0, 40);
            rect.sizeDelta = new Vector2(330, 56);
            var plate = rect.gameObject.AddComponent<Image>();
            plate.color = new Color32(43, 49, 97, 255);
            _replay = rect.gameObject.AddComponent<Button>();
            _replay.targetGraphic = plate;
            _replay.onClick.AddListener(Panels.PlayOpeningFilm);
            var label = OpeningFilmPanel.Label(rect, "Replay label", Panels.FilmFont);
            label.fontSize = Services.Get<UiSettings>().TextSize(27);
            label.text = Services.Get<IGameText>().Get("ui.intro.replay");
        }

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new HowToPlayPresenter(text, this);
        }
    }
}
