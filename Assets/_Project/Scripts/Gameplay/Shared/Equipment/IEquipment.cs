using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Shared.Equipment
{
    /// <summary>Tools and upgrades the crew owns (shared, saved) and each player's choice for the next trip.</summary>
    public interface IEquipment
    {
        /// <summary>0 = not owned; suit parts start at 0 and count as owned.</summary>
        int LevelOf(string targetId);

        bool Owns(string toolId);

        /// <summary>Tools a player may put in slots 2–4.</summary>
        IReadOnlyList<string> SelectableTools { get; }

        /// <summary>Four slots; slot 0 is always the Plasma Tether.</summary>
        IReadOnlyList<string> LoadoutOf(PlayerId player);

        int BottlesOf(PlayerId player);

        int MaxBottles { get; }

        FlyerStats StatsOf(PlayerId player);

        Verdict CheckUpgrade(string upgradeId, bool canRefineMissing = false);
    }
}
