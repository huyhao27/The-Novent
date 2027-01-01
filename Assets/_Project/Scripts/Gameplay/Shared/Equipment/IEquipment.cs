using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Shared.Equipment
{
    /// <summary>Shared upgrades and the tools and loadout of each player.</summary>
    public interface IEquipment
    {
        /// <summary>0 = not owned; suit parts start at 0 and count as owned.</summary>
        int LevelOf(string targetId);

        int LevelOf(PlayerId player, string targetId) => LevelOf(targetId);

        bool Owns(string toolId);

        bool Owns(PlayerId player, string toolId) => LevelOf(player, toolId) > 0;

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
