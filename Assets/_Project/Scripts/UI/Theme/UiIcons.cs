using Novent.Core;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.UI.Theme
{
    /// <summary>
    /// Finds the picture of a content id in the game's visual catalog. "id/state" asks for a state
    /// other than the icon, e.g. KH05/broken.
    /// </summary>
    public static class UiIcons
    {
        public static Sprite Find(UiTheme theme, string id)
        {
            if (string.IsNullOrEmpty(id) || !Services.TryGet(out IVisualCatalog catalog))
            {
                return null;
            }
            var artId = theme != null ? theme.ArtIdOf(id) : id;
            var state = VisualStates.Icon;
            var slash = artId.IndexOf('/');
            if (slash > 0)
            {
                state = artId.Substring(slash + 1);
                artId = artId.Substring(0, slash);
            }
            return catalog.TryGet(artId, state, out var entry) ? entry.Sprite : null;
        }
    }
}
