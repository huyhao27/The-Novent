using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Lamps of Scrapmaw's room tell how the fight stands.</summary>
    public static class BossLamps
    {
        public const string Core = "CORE";

        private const float WarningGain = 0.35f;
        private const float CrackedShare = 0.67f;
        private const float CrackedLevel = 0.55f;
        private const float DipLevel = 0.5f;

        /// <param name="follow">The part a lamp belongs to, see LightSourceDef.Follow.</param>
        /// <returns>Times the lamp's own strength.</returns>
        public static float Level(string follow, ICreatures creatures, float time, bool isSteady)
        {
            var boss = creatures.Boss;
            if (follow == Core)
            {
                return boss?.RoomCoreAttack is { } blast ? 1f + WarningGain * (blast.IsActive ? 1f : blast.Progress) : 1f;
            }

            if (boss == null || boss.Phase > 1)
            {
                return 0f;
            }

            var parts = creatures.Active;
            for (var i = 0; i < parts.Count; i++)
            {
                if (IsPart(parts[i].Id, follow))
                {
                    var isCracked = parts[i].Hp < parts[i].MaxHp * CrackedShare;
                    var dips = !isSteady && Mathf.Sin(time * 23f) * Mathf.Sin(time * 7.1f) <= -0.5f;
                    return !isCracked ? 1f : dips ? CrackedLevel * DipLevel : CrackedLevel;
                }
            }

            return 0f;
        }

        // "BS-1:NEO-N", compared without building the text.
        private static bool IsPart(string id, string part)
        {
            return id.Length == GameIds.Boss.Length + 1 + part.Length &&
                id.StartsWith(GameIds.Boss, System.StringComparison.Ordinal) &&
                id.EndsWith(part, System.StringComparison.Ordinal);
        }
    }
}
