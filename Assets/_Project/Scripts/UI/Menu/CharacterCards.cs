using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>Artwork and labels in web roster order.</summary>
    public static class CharacterCards
    {
        private static readonly string[] s_labels = { "viet", "niamh", "jonas", "mei" };
        private static readonly string[] s_glyphs = { "▽", "◇", "○", "□" };
        private static readonly string[] s_posters = { "MENU_Poster_Viet", "MENU_Poster_Niamh", "MENU_Poster_Jonas", "MENU_Poster_Mei" };
        private static readonly string[] s_standing = { "ILL_Standing_Viet", "ILL_Standing_Niamh", "ILL_Standing_Jonas", "ILL_Standing_Mei" };

        public static string Poster(int index) => s_posters[index];

        public static string Standing(string id) => s_standing[CharacterRoster.IndexOf(id)];

        public static string Title(UiText text, int index) => text.Get("ui.character." + s_labels[index]);

        public static string Glyph(int index) => s_glyphs[index];

        public static void Add(List<ItemModel> cards, UiText text, string selected)
        {
            for (var i = 0; i < CharacterRoster.Count; i++)
            {
                var id = CharacterRoster.At(i);
                var isSelected = id == selected;
                cards.Add(new ItemModel
                {
                    Id = id,
                    IconId = s_standing[i],
                    Title = Title(text, i),
                    Mark = isSelected ? ItemMark.Enough : ItemMark.None,
                    IsSelected = isSelected
                });
            }
        }
    }
}
