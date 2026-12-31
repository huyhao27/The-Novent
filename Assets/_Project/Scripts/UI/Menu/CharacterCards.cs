using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>Artwork and labels in web roster order.</summary>
    public static class CharacterCards
    {
        private static readonly string[] s_labels = { "viet", "niamh", "jonas", "mei" };
        // The sign on each suit, corner by corner from the middle: triangle, diamond, ring, square.
        private static readonly (int Corners, float Turn)[] s_signs = { (3, -90f), (4, 90f), (32, 0f), (4, 45f) };
        private static readonly string[] s_posters = { "MENU_Poster_Viet", "MENU_Poster_Niamh", "MENU_Poster_Jonas", "MENU_Poster_Mei" };
        private static readonly string[] s_standing = { "ILL_Standing_Viet", "ILL_Standing_Niamh", "ILL_Standing_Jonas", "ILL_Standing_Mei" };

        public static string Poster(int index) => s_posters[index];

        public static string Standing(string id) => s_standing[CharacterRoster.IndexOf(id)];

        public static string Title(UiText text, int index) => text.Get("ui.character." + s_labels[index]);

        public static (int Corners, float Turn) Sign(int index) => s_signs[index];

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
