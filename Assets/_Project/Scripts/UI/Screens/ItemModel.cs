using Novent.UI.Theme;

namespace Novent.UI.Screens
{
    /// <summary>One row, card, slot or tab, ready to show. Built by a presenter, drawn by UiItem.</summary>
    public sealed class ItemModel
    {
        public string Id;

        /// <summary>Content or picture id; null = no icon.</summary>
        public string IconId;

        /// <summary>Colour of a small square where there is no picture; null = none.</summary>
        public ColorRole? Swatch;
        public string Title;
        public string Subtitle;
        public string Value;
        public ItemMark Mark;

        /// <summary>0–3 filled stars; -1 = no star row.</summary>
        public int Stars = -1;
        public bool IsSelected;

        /// <summary>Cannot be used; still focusable so its reason can be read.</summary>
        public bool IsLocked;
        public bool IsDimmed;

        /// <summary>Empty slot: frame only.</summary>
        public bool IsEmpty;
        public string Tooltip;
    }
}
