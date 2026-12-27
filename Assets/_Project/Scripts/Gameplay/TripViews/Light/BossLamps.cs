using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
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
        private const float DipPeriod = 0.4f;
        private const float DipSeconds = 0.12f;
        private const float DipChance = 0.5f;
        private const int DipSalt = 40;

        /// <param name="lamp">One that follows a part, see LightSourceDef.Follow.</param>
        /// <param name="limit">Asked before a lamp dips.</param>
        /// <returns>Times the lamp's own strength.</returns>
        public static float Level(LightSourceDef lamp, ICreatures creatures, FlickerLimit limit, float time, bool isSteady)
        {
            var follow = lamp.Follow;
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
                    return parts[i].Hp >= parts[i].MaxHp * CrackedShare ? 1f
                        : !isSteady && Dips(lamp, limit, time) ? CrackedLevel * DipLevel
                        : CrackedLevel;
                }
            }

            return 0f;
        }

        private static bool Dips(LightSourceDef lamp, FlickerLimit limit, float time)
        {
            var beat = Mathf.FloorToInt(time / DipPeriod);
            return time - beat * DipPeriod < DipSeconds && StableHash.Share(lamp.Seed, beat, DipSalt) < DipChance &&
                limit.Allows(lamp, LampChange.Damage, beat, 0, time);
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
