using System.Collections.Generic;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>The two people to choose from, shared by "new world" and "join".</summary>
    public static class CharacterCards
    {
        private const string Viet = "viet";
        private const string Niamh = "niamh";

        public static void Add(List<ItemModel> cards, UiText text, bool isNiamh)
        {
            Add(cards, text, Viet, "ILL_Standing_Viet", !isNiamh);
            Add(cards, text, Niamh, "ILL_Standing_Niamh", isNiamh);
        }

        public static bool IsNiamh(string id)
        {
            return id == Niamh;
        }

        private static void Add(List<ItemModel> cards, UiText text, string id, string pictureId, bool isSelected)
        {
            cards.Add(new ItemModel
            {
                Id = id,
                IconId = pictureId,
                Title = text.Get("ui.character." + id),
                Mark = isSelected ? ItemMark.Enough : ItemMark.None,
                IsSelected = isSelected
            });
        }
    }
}
