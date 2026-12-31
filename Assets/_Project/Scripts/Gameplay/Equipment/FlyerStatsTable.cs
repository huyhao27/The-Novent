using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Equipment
{
    /// <summary>
    /// Suit levels to flight numbers. ThamSoDon.csv has one row per level; the two numbers an upgrade
    /// changes outside it are GameRule.csv rows named after the upgrade, and the dash cooldown without
    /// any upgrade is in the map file's dash profile.
    /// </summary>
    public sealed class FlyerStatsTable
    {
        private const string MapFile = "BeltAndCinder";
        private const int GramsPerKg = 1000;

        private readonly IContentDatabase _content;
        private readonly float _baseDashCooldown;

        public FlyerStatsTable(IContentDatabase content, string mapJson)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _baseDashCooldown = (float?)JObject.Parse(mapJson).SelectToken("DashProfile[0].DashCooldown")
                ?? throw new KeyNotFoundException($"{MapFile}.json has no DashProfile.DashCooldown.");
        }

        public static FlyerStatsTable Load(IContentDatabase content, IContentFiles files)
        {
            return new FlyerStatsTable(content, files.Map(MapFile));
        }

        public FlyerStats Read(Func<string, int> levelOf)
        {
            var thruster = levelOf(SuitPart.Thruster);
            // No row at level 0: nothing is removed.
            _content.TryNumber("SuitStats", $"suit_lv{levelOf(SuitPart.Suit)}", "DistanceOxyReduction", out var reduction);
            return new FlyerStats
            {
                MaxOxygen = _content.Number("OxygenProfile", $"oxy_lv{levelOf(SuitPart.Oxygen)}", "OxygenCapacity"),
                CargoGrams = Mathf.RoundToInt(
                    _content.Number("CargoStats", $"cargo_lv{levelOf(SuitPart.Cargo)}", "CapacityKg") * GramsPerKg),
                MaxSpeed = _content.Number("PlayerMovement", $"thruster_lv{thruster}", "MaxMoveSpeed"),
                DashCooldown = Rule(SuitPart.Thruster, thruster, "DashCooldown", _baseDashCooldown),
                DamageMultiplier = Rule(SuitPart.Suit, levelOf(SuitPart.Suit), "OxyDamageMultiplier", 1f),
                DistanceOxyReduction = reduction
            };
        }

        private float Rule(string part, int level, string field, float withoutUpgrade)
        {
            if (level == 0)
            {
                return withoutUpgrade;
            }
            foreach (var upgrade in _content.Upgrades.All)
            {
                if (upgrade.TargetId != part || upgrade.ToLevel != level)
                {
                    continue;
                }
                foreach (var row in _content.Rows("GameRule"))
                {
                    if (row.Id == $"{upgrade.Id}.{field}")
                    {
                        return row.Float("Value");
                    }
                }
            }
            throw new KeyNotFoundException($"GameRule.csv has no {field} for {part} level {level}.");
        }
    }
}
