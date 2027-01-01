using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Player;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    public sealed class FakeEquipment : IEquipment
    {
        public Dictionary<string, int> Levels { get; } = new();
        public Dictionary<PlayerId, int> PlayerLevels { get; } = new();
        public string[] Loadout { get; set; } = { GameIds.PlasmaTether, null, null, null };
        public int Bottles { get; set; }
        public int CargoGrams { get; set; } = 30000;
        public IReadOnlyList<string> SelectableTools => Array.Empty<string>();
        public int MaxBottles => 2;

        public int LevelOf(string targetId) => Levels.TryGetValue(targetId, out var level) ? level : 1;
        public int LevelOf(PlayerId player, string targetId)
            => PlayerLevels.TryGetValue(player, out var level) ? level : LevelOf(targetId);
        public bool Owns(string toolId) => true;
        public IReadOnlyList<string> LoadoutOf(PlayerId player) => Loadout;
        public int BottlesOf(PlayerId player) => Bottles;
        public FlyerStats StatsOf(PlayerId player) => new() { CargoGrams = CargoGrams };
        public Verdict CheckUpgrade(string upgradeId, bool canRefineMissing = false) => Verdict.Ok;
    }
}
