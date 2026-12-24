using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.UI.Menu
{
    /// <summary>Tells the player what is wrong with a world name before they press Create.</summary>
    public static class WorldNameRules
    {
        public static Verdict Check(IWorldLibrary worlds, string name)
        {
            var trimmed = name?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return Verdict.No("ui.create.no-name");
            }
            foreach (var world in worlds.List())
            {
                if (string.Equals(world.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return Verdict.No("ui.create.name-used");
                }
            }
            return Verdict.Ok;
        }

        /// <summary>First free "name", "name 2", "name 3"…</summary>
        public static string Suggest(IWorldLibrary worlds, string baseName)
        {
            var name = baseName;
            for (var i = 2; !Check(worlds, name).IsOk; i++)
            {
                name = baseName + " " + i;
            }
            return name;
        }
    }
}
