using System.Collections.Generic;

namespace Novent.UI.Screens
{
    /// <summary>Remembers the selected id of a list and falls back to its first item when that one is gone.</summary>
    public sealed class ItemPicker
    {
        public string Id { get; private set; }

        public void Clear()
        {
            Id = null;
        }

        /// <summary>True when the selection moved.</summary>
        public bool Select(string id)
        {
            if (Id == id)
            {
                return false;
            }
            Id = id;
            return true;
        }

        /// <summary>Marks the selected item in a freshly built list; returns it, or null for an empty list.</summary>
        public ItemModel Mark(List<ItemModel> items)
        {
            ItemModel selected = null;
            foreach (var item in items)
            {
                if (item.Id == Id && !item.IsEmpty)
                {
                    selected = item;
                }
            }
            if (selected == null && items.Count > 0 && !items[0].IsEmpty)
            {
                selected = items[0];
            }
            Id = selected?.Id;
            if (selected != null)
            {
                selected.IsSelected = true;
            }
            return selected;
        }
    }
}
