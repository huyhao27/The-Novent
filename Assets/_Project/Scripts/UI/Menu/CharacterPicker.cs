using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Screens;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    /// <summary>
    /// Runs the roster cards of the join panel. The choice becomes this machine's setting only when Keep is
    /// called, so looking around and going back changes nothing.
    /// </summary>
    internal sealed class CharacterPicker
    {
        private readonly UiItemList _list;
        private readonly UiSettings _settings;
        private readonly UiText _text;
        private readonly List<ItemModel> _cards = new();
        private string _characterId;

        public CharacterPicker(UiItemList list, UiSettings settings, UiText text)
        {
            _list = list != null ? list : throw new ArgumentNullException(nameof(list));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _text = text ?? throw new ArgumentNullException(nameof(text));
            if (_list.TryGetComponent<GridLayoutGroup>(out var grid))
            {
                var width = ((RectTransform)grid.transform).rect.width;
                var gap = grid.spacing.x;
                grid.cellSize = new Vector2((width - gap * (CharacterRoster.Count - 1)) / CharacterRoster.Count, grid.cellSize.y);
            }
            _list.Clicked += Pick;
            _list.Focused += Pick;
        }

        public void Begin()
        {
            Show(_settings.LocalCharacterId);
        }

        public void Keep()
        {
            _settings.LocalCharacterId = _characterId;
        }

        private void Pick(UiItem card)
        {
            Show(card.Model.Id);
        }

        private void Show(string id)
        {
            _characterId = id;
            _cards.Clear();
            CharacterCards.Add(_cards, _text, id);
            _list.Bind(_cards);
        }
    }
}
