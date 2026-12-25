using System.Collections.Generic;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>The list of keys, shared by "how to play" and the controls page of the settings.</summary>
    public static class KeyLines
    {
        private const string Prefix = "ui.keys.";

        public static void Add(List<ItemModel> lines, UiText text)
        {
            for (var i = 0; text.Has(Prefix + i); i++)
            {
                lines.Add(new ItemModel
                {
                    Id = i.ToString(), Title = text.Get(Prefix + i), Value = text.Get(Prefix + i + ".action")
                });
            }
        }
    }
}
