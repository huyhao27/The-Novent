using System;
using System.Collections.Generic;
using Novent.UI.Screens;
using Novent.UI.Widgets;

namespace Novent.UI.Menu
{
    /// <summary>
    /// Runs the two character cards of a panel. The choice becomes this machine's setting only when Keep is
    /// called, so looking around and going back changes nothing.
    /// </summary>
    internal sealed class CharacterPicker
    {
        private readonly UiItemList _list;
        private readonly UiSettings _settings;
        private readonly UiText _text;
        private readonly List<ItemModel> _cards = new();
        private bool _isNiamh;

        public CharacterPicker(UiItemList list, UiSettings settings, UiText text)
        {
            _list = list != null ? list : throw new ArgumentNullException(nameof(list));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _text = text ?? throw new ArgumentNullException(nameof(text));
            _list.Clicked += Pick;
            _list.Focused += Pick;
        }

        public void Begin()
        {
            Show(_settings.IsNiamh);
        }

        public void Keep()
        {
            _settings.IsNiamh = _isNiamh;
        }

        private void Pick(UiItem card)
        {
            Show(CharacterCards.IsNiamh(card.Model.Id));
        }

        private void Show(bool isNiamh)
        {
            _isNiamh = isNiamh;
            _cards.Clear();
            CharacterCards.Add(_cards, _text, isNiamh);
            _list.Bind(_cards);
        }
    }
}
